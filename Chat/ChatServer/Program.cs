using ChatServer.Core;

int port = 5000;
if (args.Length > 0 && int.TryParse(args[0], out var p)) port = p;

var store = new JsonFileMessageStore(Path.Combine(AppContext.BaseDirectory, "history.json"));
var server = new ChatServer.ChatServer(port, store);

Console.CancelKeyPress += (_, e) => { e.Cancel = true; server.Stop(); Environment.Exit(0); };

server.Start();
Console.WriteLine("Нажмите Ctrl+C для остановки.");
await Task.Delay(-1);