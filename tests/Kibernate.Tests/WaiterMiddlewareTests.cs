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

using System;
using System.IO;
using System.Threading.Tasks;
using Kibernate.Controllers;
using Kibernate.Middlewares;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kibernate.Tests;

public class NoneWaiterMiddlewareTests
{
    [Fact]
    public async Task Returns503_WhenControllerNotReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Deactivated };
        var mw = new NoneWaiterMiddleware(new ComponentConfig { ["type"] = "noneWaiter", ["default"] = "include" }, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.False(nextCalled);
        Assert.Equal(503, context.Response.StatusCode);
        Assert.Equal("Service Unavailable", await TestHttp.ReadBodyAsync(context));
    }

    [Fact]
    public async Task PassesThrough_WhenControllerReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Ready };
        var mw = new NoneWaiterMiddleware(new ComponentConfig { ["type"] = "noneWaiter", ["default"] = "include" }, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task PassesThrough_WhenExcludedByDefault()
    {
        var controller = new FakeController { Status = ControllerStatus.Deactivated };
        var mw = new NoneWaiterMiddleware(new ComponentConfig { ["type"] = "noneWaiter", ["default"] = "exclude" }, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }
}

public class FixedResponseMiddlewareTests
{
    private static ComponentConfig BaseConfig() => new()
    {
        ["type"] = "fixedResponse",
        ["default"] = "include",
        ["statusCode"] = "503",
        ["contentType"] = "text/plain",
        ["content"] = "starting",
    };

    [Fact]
    public async Task RespondsWithFixedResponse_WhenNotReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Activating };
        var mw = new FixedResponseMiddleware(BaseConfig(), NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.False(nextCalled);
        Assert.Equal(503, context.Response.StatusCode);
        Assert.Equal("text/plain", context.Response.ContentType);
        Assert.Equal("starting", await TestHttp.ReadBodyAsync(context));
    }

    [Fact]
    public async Task PassesThrough_WhenReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Ready };
        var mw = new FixedResponseMiddleware(BaseConfig(), NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task AlwaysRespond_RespondsEvenWhenReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Ready };
        var config = BaseConfig();
        config["alwaysRespond"] = "true";
        var mw = new FixedResponseMiddleware(config, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.False(nextCalled);
        Assert.Equal(503, context.Response.StatusCode);
        Assert.Equal("starting", await TestHttp.ReadBodyAsync(context));
    }

    [Fact]
    public async Task PassesThrough_WhenExcluded()
    {
        var controller = new FakeController { Status = ControllerStatus.Deactivated };
        var config = BaseConfig();
        config["default"] = "exclude";
        var mw = new FixedResponseMiddleware(config, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }
}

public class LoadingWaiterMiddlewareTests
{
    [Fact]
    public async Task ReturnsLoadingContent_WhenNotReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Activating };
        var config = new ComponentConfig
        {
            ["type"] = "loadingWaiter", ["default"] = "include", ["contentType"] = "text/html", ["content"] = "<h1>Loading...</h1>"
        };
        var mw = new LoadingWaiterMiddleware(config, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.False(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
        Assert.Equal("text/html", context.Response.ContentType);
        Assert.Equal("<h1>Loading...</h1>", await TestHttp.ReadBodyAsync(context));
    }

    [Fact]
    public async Task ReturnsDefaultContent_WhenNoContentConfigured()
    {
        var controller = new FakeController { Status = ControllerStatus.Deactivated };
        var config = new ComponentConfig
        {
            ["type"] = "loadingWaiter", ["default"] = "include", ["contentType"] = "text/plain"
        };
        var mw = new LoadingWaiterMiddleware(config, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();

        await mw.InvokeAsync(context, _ => Task.CompletedTask);

        Assert.Equal("Loading...", await TestHttp.ReadBodyAsync(context));
    }

    [Fact]
    public async Task ReturnsContentFromFile_WhenContentFileConfigured()
    {
        var controller = new FakeController { Status = ControllerStatus.Deactivated };
        var file = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(file, "custom loading page");
        try
        {
            var config = new ComponentConfig
            {
                ["type"] = "loadingWaiter", ["default"] = "include", ["contentType"] = "text/plain", ["contentFile"] = file
            };
            var mw = new LoadingWaiterMiddleware(config, NullLogger.Instance, controller);
            var context = TestHttp.CreateContext();

            await mw.InvokeAsync(context, _ => Task.CompletedTask);

            Assert.Equal("custom loading page", await TestHttp.ReadBodyAsync(context));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public async Task PassesThrough_WhenReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Ready };
        var config = new ComponentConfig
        {
            ["type"] = "loadingWaiter", ["default"] = "include", ["contentType"] = "text/html"
        };
        var mw = new LoadingWaiterMiddleware(config, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
        Assert.Equal(200, context.Response.StatusCode);
    }
}

public class ConnectWaiterMiddlewareTests
{
    [Fact]
    public async Task PassesThroughImmediately_WhenReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Ready };
        var mw = new ConnectWaiterMiddleware(new ComponentConfig { ["type"] = "connectWaiter", ["default"] = "include" }, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task WaitsUntilControllerReady()
    {
        var controller = new FakeController { Status = ControllerStatus.Activating };
        var mw = new ConnectWaiterMiddleware(new ComponentConfig { ["type"] = "connectWaiter", ["default"] = "include" }, NullLogger.Instance, controller);
        var context = TestHttp.CreateContext();
        var nextCalled = false;

        var invokeTask = mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await Task.Delay(500);
        Assert.False(invokeTask.IsCompleted);
        Assert.False(nextCalled);

        controller.Status = ControllerStatus.Ready;
        await Task.WhenAny(invokeTask, Task.Delay(TimeSpan.FromSeconds(5)));
        Assert.True(invokeTask.IsCompleted);
        Assert.True(nextCalled);
    }
}

public class UploadsAvScannerMiddlewareTests
{
    [Fact]
    public async Task NonFormRequest_PassesThroughWithoutScanning()
    {
        var config = new ComponentConfig
        {
            ["type"] = "uploadsAvScanner", ["clamavHost"] = "localhost", ["clamavPort"] = "3310"
        };
        var mw = new UploadsAvScannerMiddleware(config, NullLogger.Instance);
        var context = TestHttp.CreateContext();
        context.Request.ContentType = "application/json";
        var nextCalled = false;

        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }
}
