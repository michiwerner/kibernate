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
using System.Collections.Generic;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Kibernate.Tests;

public class KibernateEngineTests
{
    private static Config ValidConfig() => new()
    {
        Version = "0",
        Link = new ComponentConfig
        {
            ["type"] = "http",
            ["listenPort"] = "8080",
            ["servicePort"] = "8080",
            ["serviceName"] = "testtarget",
        },
        Controller = new ComponentConfig { ["type"] = "none" },
        Middlewares = new List<ComponentConfig>(),
        Extensions = new List<ComponentConfig>(),
    };

    [Fact]
    public void ValidConfig_Constructs()
    {
        var engine = new KibernateEngine(ValidConfig(), NullLogger.Instance);
        Assert.NotNull(engine);
    }

    [Fact]
    public void UnsupportedExtensionType_Throws()
    {
        var config = ValidConfig();
        config.Extensions.Add(new ComponentConfig { ["type"] = "bogus" });
        var ex = Assert.Throws<Exception>(() => new KibernateEngine(config, NullLogger.Instance));
        Assert.Contains("Unsupported extension type", ex.Message);
    }

    [Fact]
    public void UnsupportedControllerType_Throws()
    {
        var config = ValidConfig();
        config.Controller = new ComponentConfig { ["type"] = "bogus" };
        var ex = Assert.Throws<Exception>(() => new KibernateEngine(config, NullLogger.Instance));
        Assert.Contains("Unsupported controller type", ex.Message);
    }

    [Fact]
    public void UnsupportedMiddlewareType_Throws()
    {
        var config = ValidConfig();
        config.Middlewares.Add(new ComponentConfig { ["type"] = "bogus" });
        var ex = Assert.Throws<Exception>(() => new KibernateEngine(config, NullLogger.Instance));
        Assert.Contains("Unsupported middleware type", ex.Message);
    }

    [Fact]
    public void UnsupportedLinkType_Throws()
    {
        var config = ValidConfig();
        config.Link = new ComponentConfig { ["type"] = "bogus" };
        var ex = Assert.Throws<Exception>(() => new KibernateEngine(config, NullLogger.Instance));
        Assert.Contains("Unsupported link type", ex.Message);
    }

    [Fact]
    public void SupportedComponentTypes_AreWired()
    {
        var config = ValidConfig();
        config.Controller = new ComponentConfig { ["type"] = "deployment", ["namespace"] = "default", ["deployment"] = "testtarget" };
        config.Middlewares.Add(new ComponentConfig { ["type"] = "activity", ["default"] = "include" });
        config.Extensions.Add(new ComponentConfig { ["type"] = "readinessCheck", ["url"] = "http://localhost/" });
        config.Extensions.Add(new ComponentConfig { ["type"] = "companionDeployment", ["namespace"] = "default", ["deployment"] = "companion" });
        config.Extensions.Add(new ComponentConfig
        {
            ["type"] = "scheduledAlwaysOn", ["fromUTC"] = "00:00:00", ["toUTC"] = "23:59:59", ["weekdays"] = "Monday"
        });
        var engine = new KibernateEngine(config, NullLogger.Instance);
        Assert.NotNull(engine);
    }
}
