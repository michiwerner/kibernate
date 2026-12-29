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
using k8s.Models;
using Kibernate.Controllers;
using Kibernate.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kibernate.Tests;

public class DeploymentControllerTests
{
    private static ComponentConfig BaseConfig() => new()
    {
        ["type"] = "deployment",
        ["namespace"] = "default",
        ["deployment"] = "testtarget",
    };

    private static DeploymentController CreateController(ComponentConfig config)
    {
        return new DeploymentController(config, NullLogger.Instance, new ExtensionCollection());
    }

    [Fact]
    public void Constructor_ParsesIdleTimeout()
    {
        var config = BaseConfig();
        config["idleTimeout"] = "00:00:10";
        Assert.Equal(TimeSpan.FromSeconds(10), CreateController(config).IdleTimeout);
    }

    [Fact]
    public void Constructor_WithoutIdleTimeout_HasNoTimeout()
    {
        Assert.Null(CreateController(BaseConfig()).IdleTimeout);
    }

    [Theory]
    [InlineData(1, 1, ControllerStatus.Ready)]
    [InlineData(0, 1, ControllerStatus.Deactivating)]
    [InlineData(1, 0, ControllerStatus.Activating)]
    [InlineData(0, 0, ControllerStatus.Deactivated)]
    public async Task UpdateStatusAsync_MapsScaleToStatus(int specReplicas, int statusReplicas, ControllerStatus expected)
    {
        var controller = CreateController(BaseConfig());
        var scale = new V1Scale
        {
            Spec = new V1ScaleSpec { Replicas = specReplicas },
            Status = new V1ScaleStatus { Replicas = statusReplicas },
        };

        await controller.UpdateStatusAsync(scale);
        await Task.Delay(50);

        Assert.Equal(expected, controller.Status);
    }

    [Fact]
    public async Task ExecuteAsync_StatusChangeRequested_SetsStatus()
    {
        var controller = CreateController(BaseConfig());
        var context = new ControllerContext(ControllerEventType.StatusChangeRequested);
        context["newStatus"] = ControllerStatus.Ready;

        await controller.ExecuteAsync(context);
        await Task.Delay(50);

        Assert.Equal(ControllerStatus.Ready, controller.Status);
    }
}

public class NoneControllerTests
{
    [Fact]
    public void Status_IsAlwaysReady()
    {
        var controller = new NoneController(new ComponentConfig { ["type"] = "none" }, NullLogger.Instance, new ExtensionCollection());
        Assert.Equal("none", controller.Type);
        Assert.Equal(ControllerStatus.Ready, controller.Status);
    }

    [Fact]
    public void HandleOnActivity_IsNoOp()
    {
        var controller = new NoneController(new ComponentConfig { ["type"] = "none" }, NullLogger.Instance, new ExtensionCollection());
        controller.HandleOnActivity(this);
        Assert.Equal(ControllerStatus.Ready, controller.Status);
    }
}
