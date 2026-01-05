using Grpc.Core;
using Grpc.Net.Client;
using GrpcClient; // Namespace from proto generation
using System;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        var address = Environment.GetEnvironmentVariable("GRPC_SERVER_ADDRESS") ?? "http://localhost:8585";
        Console.WriteLine($"Connecting to {address}...");

        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

        using var channel = GrpcChannel.ForAddress(address);
        var client = new Greeter.GreeterClient(channel);

        // Run tasks in parallel
        var streamTask = MaintainPersistentStream(client);
        var unaryTask = RunRandomUnaryLoop(client);

        await Task.WhenAll(streamTask, unaryTask);
    }

    static async Task RunRandomUnaryLoop(Greeter.GreeterClient client)
    {
        var random = new Random();
        while (true)
        {
            try
            {
                // Random delay between 3000ms (3s) and 10000ms (10s)
                int delay = random.Next(3000, 10001);
                await Task.Delay(delay);

                Console.WriteLine($"[Unary] Sending request (waited {delay}ms)...");
                var reply = await client.SayHelloAsync(new HelloRequest { Name = "UnaryClient" });
                Console.WriteLine($"[Unary] Reply: {reply.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Unary] Error: {ex.Message}");
            }
        }
    }

    static async Task MaintainPersistentStream(Greeter.GreeterClient client)
    {
        while (true)
        {
            Console.WriteLine("[Stream] Establishing persistent connection...");
            try
            {
                using var call = client.SayHelloStream();

                // Start a background task to read responses from the server
                var readTask = Task.Run(async () =>
                {
                    try
                    {
                        await foreach (var response in call.ResponseStream.ReadAllAsync())
                        {
                            Console.WriteLine($"[Stream] Recv: {response.Message}");
                        }
                    }
                    catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled)
                    {
                        // Stream cancelled, normal shutdown or error
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[Stream] Read Error: {ex.Message}");
                    }
                });

                // Send a heartbeat every 2 seconds to keep the stream active and visible
                int count = 0;
                while (true)
                {
                    await call.RequestStream.WriteAsync(new HelloRequest { Name = $"StreamHeartbeat-{count++}" });
                    await Task.Delay(2000);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Stream] Connection lost/failed: {ex.Message}. Retrying in 5s...");
                await Task.Delay(5000);
            }
        }
    }
}
