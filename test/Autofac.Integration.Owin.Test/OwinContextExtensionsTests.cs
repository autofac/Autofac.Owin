// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Integration.Owin.Test;

public class OwinContextExtensionsTests
{
    [Fact]
    public void GetAutofacLifetimeScope_ScopeInContext()
    {
        var context = Substitute.For<IOwinContext>();
        context.GetAutofacLifetimeScope();
        context.Received().Get<ILifetimeScope>(Constants.OwinLifetimeScopeKey);
    }

    [Fact]
    public void GetAutofacLifetimeScope_NullContext()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => OwinContextExtensions.GetAutofacLifetimeScope(null!));
        Assert.Equal("context", exception.ParamName);
    }

    [Fact]
    public void RemoveAutofacLifetimeScope_NullContext()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => OwinContextExtensions.RemoveAutofacLifetimeScope(null!));
        Assert.Equal("context", exception.ParamName);
    }

    [Fact]
    public void SetAutofacLifetimeScope_ValidScope()
    {
        var instance = Substitute.For<ILifetimeScope>();

        var context = Substitute.For<IOwinContext>();
        context.SetAutofacLifetimeScope(instance);
        context.Received().Set(Constants.OwinLifetimeScopeKey, instance);
    }

    [Fact]
    public void SetAutofacLifetimeScope_NullContext()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => OwinContextExtensions.SetAutofacLifetimeScope(null!, Substitute.For<ILifetimeScope>()));
        Assert.Equal("context", exception.ParamName);
    }

    [Fact]
    public void SetAutofacLifetimeScope_NullScope()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => OwinContextExtensions.SetAutofacLifetimeScope(new OwinContext(), null!));
        Assert.Equal("scope", exception.ParamName);
    }

    [Fact]
    public void RemoveAutofacLifetimeScope_ScopeInContext()
    {
        var scope = Substitute.For<ILifetimeScope>();
        var context = Substitute.For<IOwinContext>();
        var environment = Substitute.For<IDictionary<string, object>>();

        context.Environment.Returns(environment);
        context.SetAutofacLifetimeScope(scope);
        context.RemoveAutofacLifetimeScope();

        context.Received().Set(Constants.OwinLifetimeScopeKey, scope);
        environment.Received().Remove(Constants.OwinLifetimeScopeKey);
    }
}
