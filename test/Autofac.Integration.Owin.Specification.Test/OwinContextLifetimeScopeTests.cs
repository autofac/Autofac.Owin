// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.Owin.Specification.Test;

public class OwinContextLifetimeScopeTests
{
    [Fact]
    public void GetAutofacLifetimeScopeReturnsScopeSetBySetAutofacLifetimeScope()
    {
        var instance = Substitute.For<ILifetimeScope>();
        var context = new OwinContext();
        context.SetAutofacLifetimeScope(instance);
        Assert.Same(instance, context.GetAutofacLifetimeScope());
    }

    [Fact]
    public void RemoveAutofacLifetimeScopeWithoutScopeDoesNotThrow()
    {
        var context = new OwinContext();
        var exception = Record.Exception(() => context.RemoveAutofacLifetimeScope());
        Assert.Null(exception);
    }

    [Fact]
    public async Task SetAutofacLifetimeScopeScopeIsNotDisposedAfterRequest()
    {
        var lifetimeScope = Substitute.For<ILifetimeScope>();
        using (var server = TestServer.Create(app =>
        {
            app.Use((ctx, next) =>
            {
                ctx.SetAutofacLifetimeScope(lifetimeScope);
                return next();
            });
            app.Run(context => context.Response.WriteAsync("Hello, world!"));
        }))
        {
            await server.HttpClient.GetAsync("/");
        }

        lifetimeScope.DidNotReceive().Dispose();
    }
}
