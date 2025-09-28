using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using BannedWordsFinder.Services;
using Microsoft.Extensions.DependencyInjection;



//что я тут начудила с серверами....еще раз надо изучить using Microsoft.Extensions.DependencyInjection, и еще раз проверить 
namespace BannedWordsFinder
{
    public partial class App : Application
    {

        private static Mutex mutex;
        public static IServiceProvider ServiceProvider { get; private set; }

        private void Application_Startup(object sender, StartupEventArgs e)
        {
            bool isNewInstance;
            mutex = new Mutex(true, "BannedWordsFinderMutex", out isNewInstance);

            if (!isNewInstance)
            {
                MessageBox.Show("Приложение уже запущено.");
                Application.Current.Shutdown();
                return;
            }

         
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);
            ServiceProvider = serviceCollection.BuildServiceProvider();

            if (e.Args.Length > 0 && e.Args[0].Equals("/silent", StringComparison.OrdinalIgnoreCase))
            {
                RunInSilentMode();
            }
            else
            {
                
                var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
                mainWindow.Show();
            }
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IFileProcessor, FileProcessor>(); 
            services.AddTransient<MainWindow>(); 
        }

        private void RunInSilentMode()
        {
            Console.WriteLine("Приложение запущено в безвизуальном режиме.");
            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey();
            Application.Current.Shutdown();
        }
    }
}

