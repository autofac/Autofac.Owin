// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Diagnostics.CodeAnalysis;
using Autofac.Core;
using Autofac.Core.Lifetime;
using Autofac.Core.Resolving;
using Autofac.Features.ResolveAnything;
using Autofac.Util;
using Microsoft.Owin.Builder;

namespace Autofac.Integration.Owin.Test;

public class AutofacAppBuilderExtensionsTests
{
    [SuppressMessage("CA1812", "CA1812", Justification = "Middleware is instantiated based on being a type parameter.")]
    private class TracingTestMiddleware<T> : OwinMiddleware
    {
        public TracingTestMiddleware(OwinMiddleware next)
            : base(next)
        {
        }

        public override Task Invoke(IOwinContext context)
        {
            throw new NotImplementedException();
        }
    }

    private class TestableLifetimeScope : Disposable, ILifetimeScope
    {
        public bool ScopeIsDisposed
        {
            get; set;
        }

        public IDisposer Disposer => null!;

        public object Tag => null!;

        public IComponentRegistry ComponentRegistry => null!;

        public TestableLifetimeScope()
        {
        }

        public event EventHandler<LifetimeScopeBeginningEventArgs>? ChildLifetimeScopeBeginning;

        public event EventHandler<LifetimeScopeEndingEventArgs>? CurrentScopeEnding;

        public event EventHandler<ResolveOperationBeginningEventArgs>? ResolveOperationBeginning;

        protected override void Dispose(bool disposing)
        {
            CurrentScopeEnding?.Invoke(this, new LifetimeScopeEndingEventArgs(this));
            base.Dispose(disposing);
            ScopeIsDisposed = true;
        }

        public ILifetimeScope BeginLifetimeScope()
        {
            ChildLifetimeScopeBeginning?.Invoke(this, new LifetimeScopeBeginningEventArgs(this));
            throw new NotImplementedException();
        }

        public ILifetimeScope BeginLifetimeScope(object tag)
        {
            throw new NotImplementedException();
        }

        public ILifetimeScope BeginLifetimeScope(Action<ContainerBuilder> configurationAction)
        {
            throw new NotImplementedException();
        }

        public ILifetimeScope BeginLifetimeScope(object tag, Action<ContainerBuilder> configurationAction)
        {
            throw new NotImplementedException();
        }

        public object ResolveComponent(in ResolveRequest request)
        {
            ResolveOperationBeginning?.Invoke(this, new ResolveOperationBeginningEventArgs(null!));
            throw new NotImplementedException();
        }
    }

    [Fact]
    public void DisposeScopeOnAppDisposingLifetimeScopeRequired()
    {
        var app = new AppBuilder();
        Assert.Throws<ArgumentNullException>(() => app.DisposeScopeOnAppDisposing(null!));
    }

    [Fact]
    public void DisposeScopeOnAppDisposingAppBuildRequired()
    {
        var app = (IAppBuilder)null!;
        Assert.Throws<ArgumentNullException>(() => app.DisposeScopeOnAppDisposing(new TestableLifetimeScope()));
    }

    [Fact]
    public void GenerateAllAutofacMiddleware_CreatesOnlyRegisteredMiddlewareWithACTNARS()
    {
        // Issue #9: ACTNARS causes the list of registered middleware to fail during generation.
        var builder = new ContainerBuilder();
        builder.RegisterSource(new AnyConcreteTypeNotAlreadyRegisteredSource());
        builder.RegisterType<TestMiddleware>();
        var container = builder.Build();

        var middlewareTypes = AutofacAppBuilderExtensions.GenerateAllAutofacMiddleware(container).ToArray();
        Assert.Single(middlewareTypes);
        Assert.Contains(typeof(AutofacMiddleware<TestMiddleware>), middlewareTypes);
    }

    [Fact]
    public void GenerateAllAutofacMiddleware_CreatesRegisteredMiddleware()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<TestMiddleware>();
        var container = builder.Build();

        var middlewareTypes = AutofacAppBuilderExtensions.GenerateAllAutofacMiddleware(container).ToArray();
        Assert.Single(middlewareTypes);
        Assert.Contains(typeof(AutofacMiddleware<TestMiddleware>), middlewareTypes);
    }

    [Fact]
    public async Task RemoveAutofacLifetimeScopeAfterUse()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<TestMiddleware>();
        var container = builder.Build();

        using (var server = TestServer.Create(app =>
        {
            app.Use((ctx, next) =>
            {
                try
                {
                    return next();
                }
                catch
                {
                    Assert.False(ctx.Environment.ContainsKey(Constants.OwinLifetimeScopeKey));
                    throw;
                }
            });
            app.UseAutofacLifetimeScopeInjector(container);
            app.Use<TestMiddleware>();
            app.Use((ctx, next) =>
            {
                Assert.True(ctx.Environment.ContainsKey(Constants.OwinLifetimeScopeKey));
                return next();
            });
        }))
        {
            await server.HttpClient.GetAsync("/");
        }
    }

    [Fact]
    public async Task RemoveAutofacLifetimeScopeAfterUseWhenExceptionThrown()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<TestMiddleware>();
        var container = builder.Build();

        using (var server = TestServer.Create(app =>
        {
            app.Use((ctx, next) =>
            {
                var nextInvoke = next();
                Assert.False(ctx.Environment.ContainsKey(Constants.OwinLifetimeScopeKey));
                return nextInvoke;
            });
            app.UseAutofacLifetimeScopeInjector(container);
            app.Use<TestMiddleware>();
            app.Use((ctx, next) =>
            {
                Assert.True(ctx.Environment.ContainsKey(Constants.OwinLifetimeScopeKey));
                throw new InvalidOperationException("Test Exception");
            });
        }))
        {
            try
            {
                await server.HttpClient.GetAsync("/");
            }
            catch (InvalidOperationException ex)
            {
                Assert.Equal("Test Exception", ex.Message);
            }
        }
    }

    [Fact]
    public void UseAutofacLifetimeScopeInjectorDoesNotAddWrappedMiddlewareInstancesToAppBuilder()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<TestMiddleware>();
        var container = builder.Build();
        var app = Substitute.For<IAppBuilder>();
        app.Properties.Returns(new Dictionary<string, object>());
        app.Use(Arg.Any<object>(), Arg.Any<object[]>()).Returns(app);

        app.UseAutofacLifetimeScopeInjector(container);

        app.DidNotReceive().Use(Arg.Is<object>(o => o is AutofacMiddleware<TestMiddleware>), Arg.Any<object[]>());
    }

    [Fact]
    public void UseAutofacMiddlewareAddsWrappedMiddlewareInstancesToAppBuilder()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<TestMiddleware>();
        var container = builder.Build();
        var app = Substitute.For<IAppBuilder>();
        app.Properties.Returns(new Dictionary<string, object>());
        app.Use(Arg.Any<object>(), Arg.Any<object[]>()).Returns(app);

        app.UseAutofacMiddleware(container);

        app.Received().Use(typeof(AutofacMiddleware<TestMiddleware>));
    }

    [Fact]
    public void UseMiddlewareFromContainerAddsSingleWrappedMiddlewareInstanceToAppBuilder()
    {
        var app = Substitute.For<IAppBuilder>();
        app.Properties.Returns(new Dictionary<string, object>());
        app.Use(Arg.Any<object>(), Arg.Any<object[]>()).Returns(app);

        var container = new ContainerBuilder().Build();
        app.UseAutofacLifetimeScopeInjector(container);
        app.UseMiddlewareFromContainer<TestMiddleware>();

        app.Received(1).Use(typeof(AutofacMiddleware<TestMiddleware>));
    }

    [Fact]
    public void UseMiddlewareFromContainerRequiresInjectorRegistrationFirst()
    {
        var app = Substitute.For<IAppBuilder>();
        app.Properties.Returns(new Dictionary<string, object>());
        app.Use(Arg.Any<object>(), Arg.Any<object[]>()).Returns(app);

        Assert.Throws<InvalidOperationException>(() => app.UseMiddlewareFromContainer<TestMiddleware>());
    }

    [Fact]
    public void UseAutofacMiddlewareAddsMiddlewareInTheCorrectOrder()
    {
        var builder = new ContainerBuilder();

        var traceSet = new List<Type>();

        builder.RegisterType<TracingTestMiddleware<int>>();
        builder.RegisterType<TracingTestMiddleware<bool>>();
        builder.RegisterType<TracingTestMiddleware<string>>();

        var container = builder.Build();
        var app = Substitute.For<IAppBuilder>();
        app.Properties.Returns(new Dictionary<string, object>());
        app.Use(Arg.Any<object>(), Arg.Any<object[]>()).Returns(callInfo =>
        {
            if (callInfo[0] is Type t)
            {
                traceSet.Add(t);
            }

            return app;
        });

        app.UseAutofacMiddleware(container);

        var autofacMiddleware = traceSet
            .Where(t => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(AutofacMiddleware<>))
            .ToList();

        Assert.Collection(
            autofacMiddleware,
            item => Assert.Equal(typeof(AutofacMiddleware<TracingTestMiddleware<int>>), item),
            item => Assert.Equal(typeof(AutofacMiddleware<TracingTestMiddleware<bool>>), item),
            item => Assert.Equal(typeof(AutofacMiddleware<TracingTestMiddleware<string>>), item));
    }
}
