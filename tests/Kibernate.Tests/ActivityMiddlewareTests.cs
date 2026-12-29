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
using System.Threading.Tasks;
using Kibernate.Middlewares;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kibernate.Tests;

public class ActivityMiddlewareTests
{
    private static ActivityMiddleware CreateMiddleware(ComponentConfig config)
    {
        return new ActivityMiddleware(config, NullLogger.Instance);
    }

    private static async Task<bool> InvokeAndWaitForActivity(ActivityMiddleware mw, Microsoft.AspNetCore.Http.DefaultHttpContext context)
    {
        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        mw.OnActivity += _ => tcs.TrySetResult();
        var nextCalled = false;
        await mw.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        Assert.True(nextCalled);
        return await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(2))) == tcs.Task;
    }

    [Fact]
    public async Task FiresActivity_WhenDefaultInclude()
    {
        var mw = CreateMiddleware(new ComponentConfig { ["type"] = "activity", ["default"] = "include" });
        Assert.True(await InvokeAndWaitForActivity(mw, TestHttp.CreateContext("/")));
    }

    [Fact]
    public async Task DoesNotFireActivity_WhenDefaultExclude()
    {
        var mw = CreateMiddleware(new ComponentConfig { ["type"] = "activity", ["default"] = "exclude" });
        Assert.False(await InvokeAndWaitForActivity(mw, TestHttp.CreateContext("/")));
    }

    [Fact]
    public async Task IncludePathRegex_OverridesDefaultExclude()
    {
        var config = new ComponentConfig
        {
            ["type"] = "activity", ["default"] = "exclude", ["includePathRegex"] = "^/api"
        };
        Assert.True(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/api/users")));
        Assert.False(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/other")));
    }

    [Fact]
    public async Task ExcludePathRegex_OverridesDefaultInclude()
    {
        var config = new ComponentConfig
        {
            ["type"] = "activity", ["default"] = "include", ["excludePathRegex"] = "^/health"
        };
        Assert.False(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/health")));
        Assert.True(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/api")));
    }

    [Fact]
    public async Task ExcludePathRegex_WinsOverIncludePathRegex()
    {
        var config = new ComponentConfig
        {
            ["type"] = "activity",
            ["default"] = "exclude",
            ["includePathRegex"] = "^/api",
            ["excludePathRegex"] = "secret"
        };
        Assert.False(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/api/secret")));
        Assert.True(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/api/public")));
    }

    [Fact]
    public async Task IncludeUserAgentRegex_OverridesDefaultExclude()
    {
        var config = new ComponentConfig
        {
            ["type"] = "activity", ["default"] = "exclude", ["includeUserAgentRegex"] = "^curl"
        };
        Assert.True(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/", "curl/8.0")));
        Assert.False(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/", "mozilla/5.0")));
    }

    [Fact]
    public async Task ExcludeUserAgentRegex_OverridesDefaultInclude()
    {
        var config = new ComponentConfig
        {
            ["type"] = "activity", ["default"] = "include", ["excludeUserAgentRegex"] = "kube-probe"
        };
        Assert.False(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/", "kube-probe/1.28")));
        Assert.True(await InvokeAndWaitForActivity(CreateMiddleware(config), TestHttp.CreateContext("/", "curl/8.0")));
    }

    [Fact]
    public void InvalidDefaultValue_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateMiddleware(new ComponentConfig { ["type"] = "activity", ["default"] = "bogus" }));
    }
}
