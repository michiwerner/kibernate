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
using System.Threading.Tasks;
using Kibernate.Controllers;
using Kibernate.Extensions;
using Xunit;

namespace Kibernate.Tests;

public class ExtensionCollectionTests
{
    [Fact]
    public async Task EmptyCollection_CallsNext()
    {
        var extensions = new ExtensionCollection();
        var context = new ControllerContext(ControllerEventType.DeactivationRequested);
        var nextCalled = false;

        await extensions.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task ExecutesExtensionsInOrder_ThenNext()
    {
        var log = new List<string>();
        var extensions = new ExtensionCollection
        {
            new RecordingExtension("first", log),
            new RecordingExtension("second", log),
        };
        var context = new ControllerContext(ControllerEventType.ActivationRequested);
        var nextCalled = false;

        await extensions.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.Equal(new[] { "first", "second" }, log);
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task PassesContextThroughToNext()
    {
        var extensions = new ExtensionCollection { new RecordingExtension("only", new List<string>()) };
        var context = new ControllerContext(ControllerEventType.DeactivationRequested);
        context["status"] = ControllerStatus.Ready;
        ControllerContext? seen = null;

        await extensions.InvokeAsync(context, ctx =>
        {
            seen = ctx;
            return Task.CompletedTask;
        });

        Assert.Same(context, seen);
        Assert.Equal(ControllerEventType.DeactivationRequested, seen!.EventType);
        Assert.Equal(ControllerStatus.Ready, seen["status"]);
    }
}
