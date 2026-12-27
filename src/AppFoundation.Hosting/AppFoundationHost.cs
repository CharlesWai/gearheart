using System;
using Microsoft.Extensions.Hosting;

namespace AppFoundation.Hosting;

public static class AppFoundationHost
{
    public static IHostBuilder CreateDefaultBuilder(string[] args)
    {
        if (args is null)
        {
            throw new ArgumentNullException(nameof(args));
        }

        return Host.CreateDefaultBuilder(args)
            .UseContentRoot(AppDomain.CurrentDomain.BaseDirectory);
    }
}
