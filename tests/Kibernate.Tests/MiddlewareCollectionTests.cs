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
using Xunit;

namespace Kibernate.Tests;

public class MiddlewareCollectionTests
{
    [Fact]
    public async Task EmptyCollection_CallsNext()
    {
        var middlewares = new Middlewares.MiddlewareCollection();
        var nextCalled = false;

        await middlewares.InvokeAsync(TestHttp.CreateContext(), _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task ExecutesMiddlewaresInOrder_ThenNext()
    {
        var log = new List<string>();
        var middlewares = new Middlewares.MiddlewareCollection
        {
            new RecordingMiddleware("first", log),
            new RecordingMiddleware("second", log),
            new RecordingMiddleware("third", log),
        };
        var nextCalled = false;

        await middlewares.InvokeAsync(TestHttp.CreateContext(), _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        Assert.Equal(new[] { "first", "second", "third" }, log);
        Assert.True(nextCalled);
    }
}
