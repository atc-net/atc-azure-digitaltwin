namespace Atc.Azure.DigitalTwin.Console.Sample;

public static class Program
{
    public static async Task Main()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("appsettings.development.json", optional: true, reloadOnChange: true)
            .Build();

        var digitalTwinOptions = new DigitalTwinOptions();
        configuration.GetRequiredSection("DigitalTwinOptions").Bind(digitalTwinOptions);

        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
        });

        var logger = loggerFactory.CreateLogger("Program");
        using var cts = new CancellationTokenSource();

        var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var targetDirectory = Path.GetFullPath(Path.Combine(baseDirectory, @"..\..\..\.."));
        var modelsPath = new DirectoryInfo(Path.Combine(targetDirectory, "models"));

        var modelRepositoryService = new ModelRepositoryService(
            loggerFactory,
            new DigitalTwinParser(loggerFactory));

        var modelsValid = await modelRepositoryService.ValidateModelsAsync(modelsPath);
        if (!modelsValid)
        {
            logger.LogError("Failed to validate models");
            return;
        }

        var loadedModelContent = await modelRepositoryService.LoadModelContentAsync(modelsPath);
        if (!loadedModelContent)
        {
            logger.LogError($"Failed to load models from {modelsPath.FullName}");
            return;
        }

        var digitalTwinService = new DigitalTwinService(
            loggerFactory,
            new DigitalTwinsClient(
                new Uri(digitalTwinOptions.InstanceUrl),
                digitalTwinOptions.GetTokenCredential()));

        var twinsModelData = await digitalTwinService.GetModelAsync(
            $"{Names.PressMachineModelId};{Names.PressMachineVersion}",
            cts.Token);

        if (twinsModelData is null)
        {
            var (succeeded, errorMessage) = await digitalTwinService.CreateModelsAsync(
                modelRepositoryService.GetModelsContent(),
                cts.Token);

            if (!succeeded)
            {
                logger.LogError($"Failed to upload models: {errorMessage}");
                return;
            }
        }

        var models = await digitalTwinService.GetModelsAsync(new GetModelsOptions { IncludeModelDefinition = true }, cts.Token);
        if (models is not null)
        {
            foreach (var digitalTwinsModelData in models)
            {
                if (digitalTwinsModelData.DtdlModel is null)
                {
                    continue;
                }

                logger.LogInformation(digitalTwinsModelData.Id);
                logger.LogInformation(digitalTwinsModelData.DtdlModel);
            }
        }

        const string twinId = "my-twin-id";

        var pressMachine = new PressMachine
        {
            Manufacturer = "Acme Corp",
            SerialNumber = "SN123456",
            OperationalStatus = "Running",
            MaintenanceSchedule = "Every second day",
        };

        var (createTwinSucceeded, createTwinErrorMessage) = await digitalTwinService.CreateOrReplaceDigitalTwinAsync(
            twinId,
            pressMachine,
            cts.Token);

        if (!createTwinSucceeded)
        {
            logger.LogError($"Failed to create twin: {createTwinErrorMessage}");
            return;
        }

        var twinList = await digitalTwinService.GetTwinsAsync("SELECT * FROM DIGITALTWINS", cts.Token);

        if (twinList is not null)
        {
            LogTwinCounts(logger, twinList);
        }

        var (deleteTwinSucceeded, deleteTwinErrorMessage) = await digitalTwinService.DeleteTwinAsync(
            twinId,
            cancellationToken: cts.Token);

        if (!deleteTwinSucceeded)
        {
            logger.LogError($"Failed to delete twin: {deleteTwinErrorMessage}");
        }
    }

    private static void LogTwinCounts(
        ILogger logger,
        IReadOnlyList<BasicDigitalTwin> twinList)
    {
        var twinsByModel = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var twin in twinList)
        {
            var modelId = twin.Metadata.ModelId;
            twinsByModel.TryGetValue(modelId, out var count);
            twinsByModel[modelId] = count + 1;
        }

        foreach (var (modelId, count) in twinsByModel)
        {
            logger.LogInformation($"{count} twin(s) based on model '{modelId}'.");
        }
    }
}