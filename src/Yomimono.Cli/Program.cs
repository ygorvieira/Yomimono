using Microsoft.Extensions.DependencyInjection;
using Yomimono.Core.Analysis;
using Yomimono.Core.Epub;
using Yomimono.Core.Interfaces;
using Yomimono.Core.Services;

if (args.Length < 1)
{
    Console.Error.WriteLine("Usage: yomimono input.pdf [output.epub]");
    return 1;
}

var inputPath = args[0];
var outputPath = args.Length >= 2 ? args[1] : Path.ChangeExtension(inputPath, ".epub");

if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"File not found: {inputPath}");
    return 1;
}

var services = new ServiceCollection();
services.AddSingleton<IPdfReader, Yomimono.PdfReader.PdfPigReader>();
services.AddSingleton<IContentAnalyzer, ContentAnalyzer>();
services.AddSingleton<IEpubBuilder, EpubBuilder>();
services.AddSingleton<IEpubWriter, EpubWriter>();
services.AddSingleton<ConversionOrchestrator>();

var provider = services.BuildServiceProvider();
var orchestrator = provider.GetRequiredService<ConversionOrchestrator>();

try
{
    await using var input = File.OpenRead(inputPath);
    await using var output = File.Create(outputPath);
    await orchestrator.ConvertAsync(input, output);

    Console.WriteLine($"Converted: {inputPath} -> {outputPath}");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}
