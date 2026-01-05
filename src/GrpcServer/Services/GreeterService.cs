using Grpc.Core;
using System.Net;

namespace GrpcServer.Services;

public class GreeterService(ILogger<GreeterService> logger) : Greeter.GreeterBase
{
    private readonly string _serverName = Dns.GetHostName();

    public override Task<HelloReply> SayHello(HelloRequest request, ServerCallContext context)
    {
        logger.LogInformation("SayHello received from {Name} on {Server}", request.Name, _serverName);

        return Task.FromResult(new HelloReply
        {
            Message = $"Hello {request.Name} from {_serverName}"
        });
    }

    public override async Task SayHelloStream(IAsyncStreamReader<HelloRequest> requestStream, IServerStreamWriter<HelloReply> responseStream, ServerCallContext context)
    {
        logger.LogInformation("SayHelloStream started on {Server}", _serverName);

        await foreach (var request in requestStream.ReadAllAsync())
        {
            logger.LogInformation("Stream received: {Name}", request.Name);
            await responseStream.WriteAsync(new HelloReply
            {
                Message = $"[Stream] Hello {request.Name} from {_serverName}"
            });
        }

        logger.LogInformation("SayHelloStream ended on {Server}", _serverName);
    }
}