using DbUp;
using System.Reflection;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
    ?? throw new InvalidOperationException(
        "Database connection string is missing. Set ConnectionStrings__Default.");

var upgrader = DeployChanges.To
    .PostgresqlDatabase(connectionString)
    .WithScriptsEmbeddedInAssembly(
        Assembly.GetExecutingAssembly())
    .LogToConsole()
    .Build();

var result = upgrader.PerformUpgrade();

if (!result.Successful)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine(result.Error);
    Console.ResetColor();

    Environment.ExitCode = 1;
    return;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Database migrations completed successfully!");
Console.ResetColor();