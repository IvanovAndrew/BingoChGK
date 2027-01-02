using System.Reflection;
using Bingo.Application;
using Bingo.Application.AddBingo;
using Bingo.Application.Services;
using Bingo.Domain;
using Bingo.Infrastructure;
using BingoChGK;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Supabase;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddHttpClient();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(Assembly.GetAssembly(typeof(AddBingoCommand)), Assembly.GetAssembly(typeof(BingoDescriptionShownDomainEvent))));

        var databaseOptions = new SupabaseOptions()
        {
            Schema = "bingobot",
        };
        var dbClient = new Supabase.Client(
            Environment.GetEnvironmentVariable("SUPABASE_URL"),
            Environment.GetEnvironmentVariable("SUPABASE_KEY"), databaseOptions);
        dbClient.InitializeAsync().GetAwaiter().GetResult();
        dbClient.Auth.SignIn(
            Environment.GetEnvironmentVariable("SUPABASE_EMAIL"),
            Environment.GetEnvironmentVariable("SUPABASE_PASSWORD")).GetAwaiter().GetResult();
        
        services.AddSingleton(dbClient);
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<AzureFunction>();

        services.AddSingleton<IQuestionRepository, QuestionRepository>(s =>
            ActivatorUtilities.CreateInstance<QuestionRepository>(s, dbClient));
        services.AddSingleton<QuestionSearcher>();

        services.AddSingleton<IConversationFlowManager, ConversationFlowManager>();
        
        services.AddSingleton<IBingoLookupService, BingoLookupService>();

        services.AddSingleton<IQuestionSearcher>(provider =>
            new QuestionsCacheDecorator(provider.GetRequiredService<QuestionSearcher>(),
                provider.GetRequiredService<ILogger<QuestionsCacheDecorator>>()));

        services.AddSingleton<ITelegramBot, TelegramBotImpl>(s =>
            ActivatorUtilities.CreateInstance<TelegramBotImpl>(s, Environment.GetEnvironmentVariable("token")));
        
        services.AddSingleton<IQuestionService, QuestionService>();
        services.AddSingleton<IBingoIdGenerator, BingoIdGenerator>();

        services.AddSingleton<ICommandRouter, CommandRouter>();
        services.AddSingleton<ITelegramUpdateParser, TelegramUpdateParser>();
        services.AddSingleton<IBotRequestRouter, BotRequestRouter>();
        services.AddSingleton<INewQuestionFinder, NewQuestionFinder>();
        services.AddSingleton<IChatUI, ChatUi>();
        
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<BingoRepository>();
        services.AddScoped<IBingoRepository, BingoRepositoryCacheDecorator>(provider =>
            new BingoRepositoryCacheDecorator(provider.GetRequiredService<BingoRepository>(),
                provider.GetRequiredService<ILogger<BingoRepositoryCacheDecorator>>()));
        services.AddScoped<BingoQuestionService>();
        
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBingoService, BingoService>();
        
        services.AddScoped<IQuestionRepository, QuestionRepository>();
        services.AddScoped<IBingoTrainingRepository, BingoTrainingRepository>();
        services.AddScoped<IQuestionTrainingRepository, QuestionTrainingSessionRepository>();
        services.AddScoped<IBingoActiveMessageRepository, BingoActiveMessageRepository>();
        
        services.AddScoped<IDomainRandomizer, DomainRandomizer>();
        
    })
    .Build();

host.Run();