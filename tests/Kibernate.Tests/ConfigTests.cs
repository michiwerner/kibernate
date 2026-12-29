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

using System.IO;
using Xunit;

namespace Kibernate.Tests;

public class ConfigTests
{
    [Fact]
    public void CreateFromFile_ParsesAllSections()
    {
        var yaml = @"
version: 0
link:
  type: http
  listenPort: 8080
  servicePort: 8080
  serviceName: testtarget
middlewares:
  - type: activity
    default: include
extensions:
  - type: companionDeployment
    namespace: default
    deployment: testtarget-companion1
controller:
  type: deployment
  namespace: default
  deployment: testtarget
  idleTimeout: 00:00:10
";
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".yml");
        File.WriteAllText(path, yaml);
        try
        {
            var config = Config.CreateFromFile(path);

            Assert.Equal("0", config.Version);
            Assert.Equal("http", config.Link["type"]);
            Assert.Equal("8080", config.Link["listenPort"]);
            Assert.Equal("testtarget", config.Link["serviceName"]);
            Assert.Single(config.Middlewares);
            Assert.Equal("activity", config.Middlewares[0]["type"]);
            Assert.Equal("include", config.Middlewares[0]["default"]);
            Assert.Single(config.Extensions);
            Assert.Equal("companionDeployment", config.Extensions[0]["type"]);
            Assert.Equal("testtarget-companion1", config.Extensions[0]["deployment"]);
            Assert.Equal("deployment", config.Controller["type"]);
            Assert.Equal("00:00:10", config.Controller["idleTimeout"]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void CreateFromFile_ParsesEmptyLists()
    {
        var yaml = @"
version: 0
link:
  type: http
  listenPort: 8080
  servicePort: 8080
  serviceName: testtarget
middlewares: []
extensions: []
controller:
  type: none
";
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".yml");
        File.WriteAllText(path, yaml);
        try
        {
            var config = Config.CreateFromFile(path);

            Assert.Empty(config.Middlewares);
            Assert.Empty(config.Extensions);
            Assert.Equal("none", config.Controller["type"]);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
