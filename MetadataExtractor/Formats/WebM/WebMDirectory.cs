// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.WebM;
#pragma warning disable RS0016
public sealed class WebMDirectory : Directory
{
    public const int TagTitle = 1;
    public const int TagDuration = 2;
    public const int TagDateUtc = 3;
    public const int TagMuxingApp = 4;
    public const int TagWritingApp = 5;
    public const int TagEncoder = 6;
    public const int TagComment = 7;

    static Dictionary<int, string> TagNameMap =>
        new Dictionary<int, string>
        {
            { TagTitle, "Title" },
            { TagDuration, "Duration" },
            { TagDateUtc, "Date UTC" },
            { TagMuxingApp, "Muxing App" },
            { TagWritingApp, "Writing App" },
            { TagEncoder, "Encoder" },
            { TagComment, "Comment" }
        };

    public override string Name => "WebM Directory";

    public WebMDirectory() : base(TagNameMap)
    {
        SetDescriptor(new WebMDescriptor(this));
    }
}
#pragma warning restore RS0016
