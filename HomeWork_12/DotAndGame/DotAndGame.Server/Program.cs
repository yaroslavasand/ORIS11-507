using DotAndGame.Server;

var server = new TcpGameServer();
await server.ListenAsync();
