// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.Owin.Specification.Test;

public class MiddlewareFromContainerTests
{
    [Fact]
    public async Task UseMiddlewareFromContainerUnregisteredMiddlewareThrowsInvalidOperationException()
    {
        var builder = new ContainerBuilder();
        var container = builder.Build();

        using (var server = TestServer.Create(app =>
            {
                app.UseAutofacLifetimeScopeInjector(container);
                app.UseMiddlewareFromContainer<TestMiddleware>();
                app.Run(context => context.Response.WriteAsync("Hello, world!"));
            }))
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => server.HttpClient.GetAsync("/"));
        }
    }
}
