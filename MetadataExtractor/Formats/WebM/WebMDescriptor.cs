// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.WebM;

#pragma warning disable RS0016
public class WebMDescriptor(WebMDirectory directory)
#pragma warning restore RS0016
    : TagDescriptor<WebMDirectory>(directory)
{
}
