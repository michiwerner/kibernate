/*
   Copyright 2023 Michael Werner

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Kibernate.Controllers;
using Kibernate.Extensions;
using Microsoft.AspNetCore.Http;

namespace Kibernate.Tests;

public class FakeController : IController
{
    public string Type => "fake";

    public ControllerStatus Status { get; set; } = ControllerStatus.Deactivated;

    public int ActivityCount;

    public void HandleOnActivity(object? sender)
    {
        ActivityCount++;
    }
}

public class RecordingMiddleware : Middlewares.IMiddleware
{
    public string Type => "recording";

    private readonly string _name;

    private readonly List<string> _log;

    public RecordingMiddleware(string name, List<string> log)
    {
        _name = name;
        _log = log;
    }

    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        _log.Add(_name);
        return next(context);
    }
}

public class RecordingExtension : IExtension
{
    public string? Type => "recording";

    private readonly string _name;

    private readonly List<string> _log;

    public RecordingExtension(string name, List<string> log)
    {
        _name = name;
        _log = log;
    }

    public Task InvokeAsync(ControllerContext context, ExtensionDelegate next)
    {
        _log.Add(_name);
        return next(context);
    }
}

public static class TestHttp
{
    public static DefaultHttpContext CreateContext(string path = "/", string userAgent = "test-agent")
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Headers["User-Agent"] = userAgent;
        context.Response.Body = new MemoryStream();
        return context;
    }

    public static async Task<string> ReadBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return await new StreamReader(context.Response.Body).ReadToEndAsync();
    }
}
