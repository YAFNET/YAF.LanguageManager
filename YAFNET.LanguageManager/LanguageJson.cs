/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAFNET.LanguageManager;

using System;
using System.Text.Json;

using YAFNET.LanguageManager.Utils;

/// <summary>
/// The System.Text.Json options of the language files. The files are written in the same format as before with
/// Newtonsoft.Json (indented with two spaces and the line breaks of the system, or minified; texts unescaped),
/// so a run only changes the texts that changed.
/// </summary>
internal static class LanguageJson
{
    /// <summary>
    /// Gets the options for an indented file (also used to read the files).
    /// </summary>
    public static JsonSerializerOptions Indented { get; } = Create(true);

    /// <summary>
    /// Gets the options for a minified file.
    /// </summary>
    public static JsonSerializerOptions Minified { get; } = Create(false);

    private static JsonSerializerOptions Create(bool indented)
    {
        return new JsonSerializerOptions
        {
            WriteIndented = indented,
            NewLine = Environment.NewLine,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Encoder = MinimalJsonEncoder.Instance
        };
    }
}
