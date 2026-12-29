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
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Kibernate.Controllers;
using Kibernate.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kibernate.Tests;

public class CompanionDeploymentExtensionTests
{
    private static ComponentConfig BaseConfig() => new()
    {
        ["type"] = "companionDeployment",
        ["namespace"] = "default",
        ["deployment"] = "testtarget-companion1",
    };

    [Fact]
    public void ValidConfig_Constructs()
    {
        var ext = new CompanionDeploymentExtension(BaseConfig(), NullLogger.Instance);
        Assert.Equal("companionDeployment", ext.Type);
    }

    [Fact]
    public void HeadStartAndDelayStart_Throws()
    {
        var config = BaseConfig();
        config["headStart"] = "00:00:01";
        config["delayStart"] = "00:00:01";
        Assert.Throws<InvalidOperationException>(() => new CompanionDeploymentExtension(config, NullLogger.Instance));
    }

    [Fact]
    public void HeadStopAndDelayStop_Throws()
    {
        var config = BaseConfig();
        config["headStop"] = "00:00:01";
        config["delayStop"] = "00:00:01";
        Assert.Throws<InvalidOperationException>(() => new CompanionDeploymentExtension(config, NullLogger.Instance));
    }
}

public class ScheduledAlwaysOnExtensionTests
{
    private static string AllWeekdays() =>
        string.Join(",", Enum.GetNames<DayOfWeek>());

    private static ComponentConfig ConfigForWindow(TimeSpan from, TimeSpan to, string weekdays, bool autostart = false)
    {
        var config = new ComponentConfig
        {
            ["type"] = "scheduledAlwaysOn",
            ["fromUTC"] = from.ToString(@"hh\:mm\:ss"),
            ["toUTC"] = to.ToString(@"hh\:mm\:ss"),
            ["weekdays"] = weekdays,
        };
        if (autostart)
        {
            config["autostart"] = "true";
        }
        return config;
    }

    private static async Task<bool> InvokeAndCheckNext(ScheduledAlwaysOnExtension ext, ControllerContext context)
    {
        var nextCalled = false;
        await ext.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        return nextCalled;
    }

    [Fact]
    public async Task DeactivationRequested_InsideWindow_BlocksNext()
    {
        var now = DateTime.Now;
        var ext = new ScheduledAlwaysOnExtension(
            ConfigForWindow(now.TimeOfDay - TimeSpan.FromHours(1), now.TimeOfDay + TimeSpan.FromHours(1), DateTime.Now.DayOfWeek.ToString()),
            NullLogger.Instance);
        var context = new ControllerContext(ControllerEventType.DeactivationRequested);

        Assert.False(await InvokeAndCheckNext(ext, context));
    }

    [Fact]
    public async Task DeactivationRequested_OutsideWindow_CallsNext()
    {
        var now = DateTime.Now;
        var ext = new ScheduledAlwaysOnExtension(
            ConfigForWindow(now.TimeOfDay - TimeSpan.FromHours(3), now.TimeOfDay - TimeSpan.FromHours(2), AllWeekdays()),
            NullLogger.Instance);
        var context = new ControllerContext(ControllerEventType.DeactivationRequested);

        Assert.True(await InvokeAndCheckNext(ext, context));
    }

    [Fact]
    public async Task DeactivationRequested_OnWrongWeekday_CallsNext()
    {
        var tomorrow = DateTime.Now.AddDays(1).DayOfWeek.ToString();
        var ext = new ScheduledAlwaysOnExtension(
            ConfigForWindow(TimeSpan.Zero, TimeSpan.FromHours(23) + TimeSpan.FromMinutes(59), tomorrow),
            NullLogger.Instance);
        var context = new ControllerContext(ControllerEventType.DeactivationRequested);

        Assert.True(await InvokeAndCheckNext(ext, context));
    }

    [Fact]
    public async Task ActivationRequested_AlwaysCallsNext_EvenInsideWindow()
    {
        var now = DateTime.Now;
        var ext = new ScheduledAlwaysOnExtension(
            ConfigForWindow(now.TimeOfDay - TimeSpan.FromHours(1), now.TimeOfDay + TimeSpan.FromHours(1), AllWeekdays()),
            NullLogger.Instance);
        var context = new ControllerContext(ControllerEventType.ActivationRequested);

        Assert.True(await InvokeAndCheckNext(ext, context));
    }

    [Fact]
    public void InvalidWeekday_Throws()
    {
        var config = ConfigForWindow(TimeSpan.Zero, TimeSpan.FromHours(1), "Funday");
        Assert.Throws<ArgumentException>(() => new ScheduledAlwaysOnExtension(config, NullLogger.Instance));
    }

    [Fact]
    public async Task RunAsync_WithoutAutostart_ReturnsImmediately()
    {
        var ext = new ScheduledAlwaysOnExtension(ConfigForWindow(TimeSpan.Zero, TimeSpan.FromHours(1), AllWeekdays()), NullLogger.Instance);
        var run = ext.RunAsync();
        Assert.True(await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(2))) == run);
    }
}

public class ReadinessCheckExtensionTests
{
    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static HttpListener StartServer(int port, int statusCode)
    {
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();
        _ = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                var ctx = await listener.GetContextAsync();
                ctx.Response.StatusCode = statusCode;
                ctx.Response.Close();
            }
        });
        return listener;
    }

    [Fact]
    public async Task StatusChangeToReady_WaitsForReadinessEndpoint_ThenCallsNext()
    {
        var port = FreePort();
        using var server = StartServer(port, 200);
        var ext = new ReadinessCheckExtension(
            new ComponentConfig { ["type"] = "readinessCheck", ["url"] = $"http://127.0.0.1:{port}/" },
            NullLogger.Instance);
        var context = new ControllerContext(ControllerEventType.StatusChangeRequested);
        context["newStatus"] = ControllerStatus.Ready;
        var nextCalled = false;

        await ext.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task StatusChangeToNonReady_CallsNextImmediately()
    {
        var ext = new ReadinessCheckExtension(
            new ComponentConfig { ["type"] = "readinessCheck", ["url"] = "http://127.0.0.1:1/" },
            NullLogger.Instance);
        var context = new ControllerContext(ControllerEventType.StatusChangeRequested);
        context["newStatus"] = ControllerStatus.Deactivated;
        var nextCalled = false;

        await ext.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task OtherEvents_CallNextImmediately()
    {
        var ext = new ReadinessCheckExtension(
            new ComponentConfig { ["type"] = "readinessCheck", ["url"] = "http://127.0.0.1:1/" },
            NullLogger.Instance);
        var nextCalled = false;

        await ext.InvokeAsync(new ControllerContext(ControllerEventType.ActivationRequested), _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }
}
