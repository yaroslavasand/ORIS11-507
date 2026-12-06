using System.Net;
using MyHttpServer.Framework.Handlers;

namespace MyHttpServer.Framework.UnitTests.Handlers;

[TestClass]
public sealed class RequestHandlerTests
{
    [TestMethod]
    public async Task HandleNextAsync_ChainBuilt_TransfersControlToNext()
    {
        var first = new RecordingHandler(true);
        var second = new RecordingHandler(false);

        first.SetNext(second);

        await first.HandleAsync(CreateContext());

        Assert.IsTrue(first.WasCalled);
        Assert.IsTrue(second.WasCalled);
    }

    [TestMethod]
    public async Task HandleNextAsync_NoNextHandler_CompletesWithoutError()
    {
        var handler = new RecordingHandler(true);

        await handler.HandleAsync(CreateContext());

        Assert.IsTrue(handler.WasCalled);
    }

    [TestMethod]
    public void SetNext_Handler_ReturnsNextForChaining()
    {
        var first = new RecordingHandler(true);
        var second = new RecordingHandler(true);

        RequestHandler returned = first.SetNext(second);

        Assert.AreSame(second, returned);
    }

    private static HttpListenerContext CreateContext()
    {
        return null!;
    }
}

public sealed class RecordingHandler : RequestHandler
{
    private readonly bool _passToNext;

    public bool WasCalled { get; private set; }

    public RecordingHandler(bool passToNext)
    {
        _passToNext = passToNext;
    }

    public override async Task HandleAsync(HttpListenerContext context)
    {
        WasCalled = true;

        if (_passToNext)
        {
            await HandleNextAsync(context);
        }
    }
}
