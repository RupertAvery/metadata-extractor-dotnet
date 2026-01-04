// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.WebM
{
#pragma warning disable RS0016
    public sealed class WebMMetadataReader
    {
        // EBML / Matroska element IDs (subset)
        private const uint Ebml = 0x1A45DFA3;
        private const uint Segment = 0x18538067;
        private const uint Info = 0x1549A966;

        // Info elements
        private const uint Title = 0x7BA9;
        private const uint Duration = 0x4489;
        private const uint DateUtc = 0x4461;
        private const uint MuxingApp = 0x4D80;
        private const uint WritingApp = 0x5741;

        private const uint Tags = 0x1254C367;
        private const uint Tag = 0x7373;
        private const uint SimpleTag = 0x67C8;
        private const uint TagName = 0x45A3;
        private const uint TagString = 0x4487;
        //private const uint TagBinary = 0x4485;

        public static bool CanProcess(Stream stream)
        {
            if (!stream.CanSeek || stream.Length < 4)
                return false;

            long pos = stream.Position;
            try
            {
                return ReadUInt32(stream) == Ebml;
            }
            finally
            {
                stream.Position = pos;
            }
        }

        public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
        {
            List<Directory> directories = new List<Directory>();

            var reader = new BinaryReader(stream);
            var directory = new WebMDirectory();
            directories.Add(directory);

            try
            {
                ParseEbml(reader, directory);
            }
            catch (Exception ex)
            {
                directory.AddError("WebM parsing error: " + ex.Message);
            }

            return directories;
        }

        private static void ParseEbml(BinaryReader reader, WebMDirectory dir)
        {
            // Skip EBML header
            ReadElement(reader, out uint id, out ulong size);
            reader.BaseStream.Seek((long)size, SeekOrigin.Current);

            // Read elements until Segment found
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                ReadElement(reader, out id, out size);

                long elementEnd = reader.BaseStream.Position + (long)size;

                if (id == Segment)
                {
                    ParseSegment(reader, elementEnd, dir);
                    return;
                }

                reader.BaseStream.Seek((long)size, SeekOrigin.Current);
            }
        }

        private static void ParseSegment(BinaryReader reader, long segmentEnd, WebMDirectory dir)
        {
            while (reader.BaseStream.Position < segmentEnd)
            {
                ReadElement(reader, out uint id, out ulong size);
                long elementEnd = reader.BaseStream.Position + (long)size;

                switch (id)
                {
                    case Info:
                        ParseInfo(reader, elementEnd, dir);
                        break;

                    case Tags:
                        ParseTags(reader, elementEnd, dir);
                        break;

                    default:
                        reader.BaseStream.Seek((long)size, SeekOrigin.Current);
                        break;
                }
            }
        }

        private static void ParseTags(BinaryReader reader, long tagsEnd, WebMDirectory dir)
        {
            while (reader.BaseStream.Position < tagsEnd)
            {
                ReadElement(reader, out uint id, out ulong size);
                long elementEnd = reader.BaseStream.Position + (long)size;

                if (id == Tag)
                {
                    ParseTag(reader, elementEnd, dir);
                }
                else
                {
                    reader.BaseStream.Seek((long)size, SeekOrigin.Current);
                }
            }
        }

        private static void ParseTag(BinaryReader reader, long tagEnd, WebMDirectory dir)
        {
            while (reader.BaseStream.Position < tagEnd)
            {
                ReadElement(reader, out uint id, out ulong size);
                long elementEnd = reader.BaseStream.Position + (long)size;

                if (id == SimpleTag)
                {
                    ParseSimpleTag(reader, elementEnd, dir);
                }
                else
                {
                    reader.BaseStream.Seek((long)size, SeekOrigin.Current);
                }
            }
        }

        private static void ParseSimpleTag(BinaryReader reader, long simpleTagEnd, WebMDirectory dir)
        {
            string? name = null;
            string? value = null;

            while (reader.BaseStream.Position < simpleTagEnd)
            {
                ReadElement(reader, out uint id, out ulong size);
                long dataPos = reader.BaseStream.Position;

                switch (id)
                {
                    case TagName:
                        name = ReadUtf8(reader, size);
                        break;

                    case TagString:
                        value = ReadUtf8(reader, size);
                        break;

                    case SimpleTag: // nested SimpleTag
                        ParseSimpleTag(reader, dataPos + (long)size, dir);
                        break;

                    default:
                        break;
                }

                reader.BaseStream.Position = dataPos + (long)size;
            }

            MapTag(name, value, dir);
        }

        private static void MapTag(string? name, string? value, WebMDirectory dir)
        {
            if (string.IsNullOrEmpty(name) || value is null)
                return;

            switch (name!.ToUpperInvariant())
            {
                case "COMMENT":
                    dir.Set(WebMDirectory.TagComment, value);
                    break;

                case "ENCODER":
                    dir.Set(WebMDirectory.TagWritingApp, value);
                    break;

                case "TITLE":
                    dir.Set(WebMDirectory.TagTitle, value);
                    break;

                default:
                    // Optional: store unknown tags later
                    break;
            }
        }

        private static void ParseInfo(BinaryReader reader, long infoEnd, WebMDirectory dir)
        {
            while (reader.BaseStream.Position < infoEnd)
            {
                ReadElement(reader, out uint id, out ulong size);
                long dataPos = reader.BaseStream.Position;

                try
                {
                    switch (id)
                    {
                        case Title:
                            dir.Set(WebMDirectory.TagTitle, ReadUtf8(reader, size));
                            break;

                        case MuxingApp:
                            dir.Set(WebMDirectory.TagMuxingApp, ReadUtf8(reader, size));
                            break;

                        case WritingApp:
                            dir.Set(WebMDirectory.TagWritingApp, ReadUtf8(reader, size));
                            break;

                        case Duration:
                            dir.Set(WebMDirectory.TagDuration, ReadFloat(reader, size));
                            break;

                        case DateUtc:
                            dir.Set(WebMDirectory.TagDateUtc, ReadDate(reader, size));
                            break;

                        default:
                            break;
                    }
                }
                catch
                {
                    // Swallow malformed fields
                }

                reader.BaseStream.Position = dataPos + (long)size;
            }
        }

        #region EBML Helpers

        private static void ReadElement(BinaryReader reader, out uint id, out ulong size)
        {
            id = (uint)ReadEbmlId(reader, out _);
            size = ReadEbmlSize(reader, out _);
        }

        private static ulong ReadEbmlId(BinaryReader reader, out int length)
        {
            byte first = reader.ReadByte();
            length = 1;

            byte mask = 0x80;
            while ((first & mask) == 0)
            {
                mask >>= 1;
                length++;
            }

            ulong value = first;
            for (int i = 1; i < length; i++)
                value = (value << 8) | reader.ReadByte();

            return value;
        }

        private static ulong ReadEbmlSize(BinaryReader reader, out int length)
        {
            byte first = reader.ReadByte();
            length = 1;

            byte mask = 0x80;
            while ((first & mask) == 0)
            {
                mask >>= 1;
                length++;
            }

            ulong value = (ulong)(first & (mask - 1));
            for (int i = 1; i < length; i++)
                value = (value << 8) | reader.ReadByte();

            return value;
        }



        private static uint ReadUInt32(Stream stream)
        {
#if NETSTANDARD2_0
            byte[] buffer = new byte[4];
#pragma warning disable CA2022
            stream.Read(buffer, 0, 4);
#pragma warning restore CA2022
#endif


#if NETSTANDARD2_1_OR_GREATER || NET8_0_OR_GREATER
            Span<byte> buffer = stackalloc byte[4];
#pragma warning disable CA2022
            stream.Read(buffer);
#pragma warning restore CA2022
#endif

            return (uint)(
                buffer[0] << 24 |
                buffer[1] << 16 |
                buffer[2] << 8 |
                buffer[3]);
        }

        private static string ReadUtf8(BinaryReader reader, ulong size)
        {
            return Encoding.UTF8.GetString(reader.ReadBytes((int)size));
        }

        private static double ReadFloat(BinaryReader reader, ulong size)
        {
            if (size == 4)
                return BitConverter.ToSingle(ReadBigEndian(reader, 4), 0);

            if (size == 8)
                return BitConverter.ToDouble(ReadBigEndian(reader, 8), 0);

            throw new InvalidDataException();
        }

        private static byte[] ReadBigEndian(BinaryReader reader, int length)
        {
            var bytes = reader.ReadBytes(length);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(bytes);
            return bytes;
        }

        private static DateTime ReadDate(BinaryReader reader, ulong size)
        {
            // Matroska DateUTC: nanoseconds since 2001-01-01
            long nanos = BitConverter.ToInt64(ReadBigEndian(reader, (int)size), 0);
            return new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                .AddTicks(nanos / 100);
        }

        #endregion
    }

#pragma warning restore RS0016

}
