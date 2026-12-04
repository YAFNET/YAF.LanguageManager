/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * http://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAFNET.LanguageManager;

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Class Page.
/// </summary>
public class Page
{
    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    /// <value>The name.</value>
    [JsonPropertyName("@name")]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the resource.
    /// </summary>
    /// <value>The resource.</value>
    [JsonConverter(typeof(ResourceListConverter))]
    public List<Resource> Resource { get; set; }
}

/// <summary>
/// Reads the texts of a language page: an array, or a single object if the page has only one text
/// (the language files were converted from xml). They are always written as an array.
/// </summary>
internal sealed class ResourceListConverter : JsonConverter<List<Resource>>
{
    public override List<Resource> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.StartArray => JsonSerializer.Deserialize<List<Resource>>(ref reader, options),
            JsonTokenType.StartObject => [JsonSerializer.Deserialize<Resource>(ref reader, options)],
            _ => throw new JsonException($"Unexpected token {reader.TokenType} for the texts of a language page.")
        };
    }

    public override void Write(Utf8JsonWriter writer, List<Resource> value, JsonSerializerOptions options)
    {
        JsonSerializer.Serialize(writer, value, options);
    }
}

/// <summary>
/// Class Resource.
/// </summary>
public class Resource
{
    [JsonPropertyName("@tag")]
    public string Tag { get; set; }

    [JsonPropertyName("#text")]
    public string Text { get; set; }
}

public class Resources
{
    [JsonPropertyName("@language")]
    public string Language { get; set; }

    [JsonPropertyName("@code")]
    public string Code { get; set; }

    [JsonPropertyName("page")]
    public List<Page> Page { get; set; }
}

public class ResourcesFile
{
    public Resources Resources { get; set; }
}