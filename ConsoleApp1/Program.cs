// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Jpeg;
using MetadataExtractor.Formats.Png;
using MetadataExtractor.Formats.QuickTime;
using Directory = MetadataExtractor.Directory;


//var bigendian = @"D:\Backup\final\character\361480692-2b0787c8-51aa-4566-a805-0cecd54226ae.jpg";
//var unicode = @"D:\Backup\final\character\338819806-4bc1ebcf-6edb-4545-92e5-ff2fc4f7cfb2.jpg";

//IEnumerable<Directory> directories = JpegMetadataReader.ReadMetadata(unicode);


//var tag = directories.Where(d => d.Tags.Any(d => d.Name == "User Comment")).SelectMany(d => d.Tags).First();

//Console.WriteLine(tag.Description);

//Console.ReadLine();



var mp4 = @"D:\Backup\final\Test\c23e578a-8257-4682-9534-65a30a788722.mp4";
var stream = new FileStream(mp4, FileMode.Open);
IEnumerable<Directory> directories = QuickTimeMetadataReader.ReadMetadata(stream);
