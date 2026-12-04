namespace YAFNET.LanguageManager.Tests;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

using YAFNET.LanguageManager.Utils;

public class CommandLineParametersTests
{
    [Fact]
    public void ParsesTextLinesAndSwitches()
    {
        using var parameters = new CommandLineParameters([" C:\\Lang ", "-Sync", "/Minify", "-out:Value", "second"], false);

        Assert.Equal(2, parameters.TextCount);
        Assert.Equal("C:\\Lang", parameters.TextLines[0]);
        Assert.Equal("second", parameters[1]);
        Assert.True(parameters["sync"]);
        Assert.True(parameters["minify"]);
        Assert.False(parameters["uglify"]);
        Assert.Null(parameters.Switches["sync"]);
        Assert.Equal("value", parameters.Switches["out"]);
    }

    [Fact]
    public void CaseSensitiveMode_KeepsValueCase()
    {
        using var parameters = new CommandLineParameters(["-Out:Value"], true);

        Assert.Equal("Value", parameters.Switches["Out"]);
        Assert.Equal(0, parameters.TextCount);
    }

    [Fact]
    public void IntIndexer_OutOfRange_Throws()
    {
        using var parameters = new CommandLineParameters(["only"], false);

        Assert.Equal("only", parameters[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => parameters[1]);
    }
}

[Collection(NonParallelCollection.Name)]
public sealed class DebugHelperTests : IDisposable
{
    private readonly StringWriter trace = new();

    private readonly TextWriterTraceListener listener;

    private readonly TextWriter originalOut = Console.Out;

    private readonly StringWriter console = new();

    public DebugHelperTests()
    {
        this.listener = new TextWriterTraceListener(this.trace);
        Trace.Listeners.Add(this.listener);
        Console.SetOut(this.console);
    }

    [Fact]
    public void DisplayAndLogMessage_WritesToConsoleAndTrace()
    {
        DebugHelper.DisplayAndLogMessage("hello world");
        Trace.Flush();

        Assert.Contains("hello world", this.console.ToString());
        Assert.Contains("hello world", this.trace.ToString());
    }

    [Fact]
    public void DebugExceptionMessage_LogsWholeExceptionChain()
    {
        Exception exception;

        try
        {
            throw new InvalidOperationException("outer", new ArgumentException("inner"));
        }
        catch (Exception ex)
        {
            exception = ex;
        }

        DebugHelper.DebugExceptionMessage(exception);
        Trace.Flush();

        var log = this.trace.ToString();
        Assert.Contains("outer", log);
        Assert.Contains("inner", log);
        Assert.Contains($"Machine: {Environment.MachineName}", log);
    }

    [Fact]
    public void DebugExceptionMessage_WithNull_DoesNothing()
    {
        DebugHelper.DebugExceptionMessage(null);
        Trace.Flush();

        Assert.Empty(this.trace.ToString());
    }

    public void Dispose()
    {
        Trace.Listeners.Remove(this.listener);
        Console.SetOut(this.originalOut);
        this.listener.Dispose();
    }
}

[Collection(NonParallelCollection.Name)]
public sealed class SaveDebugTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "YafLangMgrTests", Guid.NewGuid().ToString("N"));

    public SaveDebugTests() => Directory.CreateDirectory(this.folder);

    private string LogPath => Path.Combine(this.folder, "test.log");

    [Fact]
    public void Dispose_WritesTracedMessagesToLogFile()
    {
        using (new SaveDebug(this.folder, "test.log"))
        {
            Trace.TraceError("first message");
        }

        Assert.Contains("first message", File.ReadAllText(this.LogPath));
    }

    [Fact]
    public void Dispose_AppendsToExistingLogFile()
    {
        File.WriteAllText(this.LogPath, "existing" + Environment.NewLine);

        using (new SaveDebug(this.folder, "test.log"))
        {
            Trace.TraceError("appended message");
        }

        var content = File.ReadAllText(this.LogPath);
        Assert.StartsWith("existing", content);
        Assert.Contains("appended message", content);
    }

    [Fact]
    public void Dispose_WithoutMessages_DoesNotCreateLogFile()
    {
        using (new SaveDebug(this.folder, "test.log"))
        {
        }

        Assert.False(File.Exists(this.LogPath));
    }

    [Fact]
    public void Dispose_WhenLogCannotBeWritten_SwallowsException()
    {
        var debug = new SaveDebug(Path.Combine(this.folder, "missing"), "test.log");
        Trace.TraceError("lost message");

        var exception = Record.Exception(debug.Dispose);

        Assert.Null(exception);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(this.folder, true);
        }
        catch (IOException)
        {
            // best effort cleanup
        }
    }
}

public class LanguageFileTests
{
    [Fact]
    public void Deserialize_ReadsSingleResourceAsList_AndWritesArray()
    {
        var page = JsonSerializer.Deserialize<Page>(
            """{"@name":"COMMON","Resource":{"@tag":"OK","#text":"Ok"}}""",
            LanguageJson.Minified);

        var resource = Assert.Single(page.Resource);
        Assert.Equal("Ok", resource.Text);

        Assert.Equal(
            """{"@name":"COMMON","Resource":[{"@tag":"OK","#text":"Ok"}]}""",
            JsonSerializer.Serialize(page, LanguageJson.Minified));
    }

    [Theory]
    [InlineData("""{"@name":"COMMON","Resource":"text"}""")]
    [InlineData("""{"@name":"COMMON","Resource":1}""")]
    public void Deserialize_BrokenResources_Throw(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Page>(json, LanguageJson.Minified));
    }

    [Fact]
    public void Deserialize_ReadsArrayOfResources()
    {
        var page = JsonSerializer.Deserialize<Page>(
            """{"@name":"COMMON","Resource":[{"@tag":"OK","#text":"Ok"},{"@tag":"NO","#text":"No"}]}""",
            LanguageJson.Indented);

        Assert.Equal("COMMON", page.Name);
        Assert.Equal(2, page.Resource.Count);
        Assert.Equal("No", page.Resource[1].Text);
    }

    [Fact]
    public void Serialize_Indented_WritesTheNewtonsoftFormat()
    {
        var file = new ResourcesFile
        {
            Resources = new Resources
            {
                Language = "Deutsch",
                Code = "de",
                Page =
                [
                    new Page
                    {
                        Name = "DEFAULT",
                        Resource =
                        [
                            new Resource { Tag = "HTML", Text = "<b>Grüße</b> & \"Zitat\" \\ 😀\u00a0Ende\nZeile 2" },
                            new Resource { Tag = "EMPTY", Text = null }
                        ]
                    },
                    new Page { Name = "NONE", Resource = [] }
                ]
            }
        };

        // the output of Newtonsoft.Json (JsonSerializer with Formatting.Indented) for the same object
        const string Newtonsoft =
            "{\r\n  \"Resources\": {\r\n    \"@language\": \"Deutsch\",\r\n    \"@code\": \"de\",\r\n    \"page\": [\r\n      {\r\n"
            + "        \"@name\": \"DEFAULT\",\r\n        \"Resource\": [\r\n          {\r\n            \"@tag\": \"HTML\",\r\n"
            + "            \"#text\": \"<b>Grüße</b> & \\\"Zitat\\\" \\\\ 😀\u00a0Ende\\nZeile 2\"\r\n          },\r\n          {\r\n"
            + "            \"@tag\": \"EMPTY\",\r\n            \"#text\": null\r\n          }\r\n        ]\r\n      },\r\n      {\r\n"
            + "        \"@name\": \"NONE\",\r\n        \"Resource\": []\r\n      }\r\n    ]\r\n  }\r\n}";

        Assert.Equal(Newtonsoft.Replace("\r\n", Environment.NewLine), JsonSerializer.Serialize(file, LanguageJson.Indented));
    }

    [Fact]
    public void Serialize_UsesYafPropertyNames()
    {
        var file = new ResourcesFile
        {
            Resources = new Resources
            {
                Language = "German",
                Code = "de",
                Page = [new Page { Name = "COMMON", Resource = [new Resource { Tag = "OK", Text = "Ok" }] }]
            }
        };

        var json = JsonSerializer.Serialize(file, LanguageJson.Minified);

        Assert.Equal(
            """{"Resources":{"@language":"German","@code":"de","page":[{"@name":"COMMON","Resource":[{"@tag":"OK","#text":"Ok"}]}]}}""",
            json);
    }
}
