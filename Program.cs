using Microsoft.Extensions.Hosting;
using Microsoft.Azure.Functions.Worker;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication() // Hata veren satırı bu şekilde güncelledik
    .Build();

host.Run();