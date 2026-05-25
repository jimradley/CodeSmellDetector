using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace CodeSmellDetector;

public sealed partial class MainPage : Page
{
    private const string ModelId = "gpt-4o";

    private const string SystemPrompt =
        "You are an expert C# code reviewer with tools to explore the filesystem. " +
        "Always start by calling GetFileInfo on the target file and include a one-line header in your response: filename, line count, and last-modified date. " +
        "When given a file path, then call ReadSourceFile and review it. " +
        "When given a folder path, call GetLastModifiedFile first to find the most recently changed file, then GetFileInfo and ReadSourceFile on it. " +
        "Present findings grouped under these headings (omit any with no findings): " +
        "**Naming**, **Method Design**, **Null Safety**, **Error Handling**, **Structure**. " +
        "Each finding: one line — what it is and where. End with a one-sentence verdict.";

    public MainPage()
    {
        InitializeComponent();
    }

    private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        var input = FilePathBox.Text.Trim();
        if (string.IsNullOrEmpty(input))
        {
            SetFormattedText("Please enter a file or folder path.");
            return;
        }

        AnalyzeButton.IsEnabled = false;
        LoadingRing.IsActive = true;
        ResultText.Blocks.Clear();
        ToolCallStatus.Text = "";
        ToolCallStatus.Visibility = Visibility.Collapsed;

        try
        {
            var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
            if (string.IsNullOrEmpty(apiKey))
            {
                SetFormattedText("Error: OPENAI_API_KEY environment variable not set.");
                return;
            }

            var kernel = Kernel.CreateBuilder()
                .AddOpenAIChatCompletion(ModelId, apiKey)
                .Build();

            kernel.Plugins.AddFromObject(new CodeAnalysisPlugin(), "CodeAnalysis");

            // Intercept function calls to show them in the UI as they happen.
            var calledFunctions = new List<string>();
            var dispatcher = DispatcherQueue;
            kernel.FunctionInvocationFilters.Add(new FunctionCallStatusFilter(name =>
            {
                dispatcher.TryEnqueue(() =>
                {
                    calledFunctions.Add(name);
                    ToolCallStatus.Text = "Tools: " + string.Join(" → ", calledFunctions);
                    ToolCallStatus.Visibility = Visibility.Visible;
                });
            }));

            var chatService = kernel.GetRequiredService<IChatCompletionService>();

            var history = new ChatHistory();
            history.AddSystemMessage(SystemPrompt);
            history.AddUserMessage($"Review for code smells: {input}");

            var settings = new OpenAIPromptExecutionSettings
            {
                ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions
            };

            var sb = new StringBuilder();

            await foreach (var chunk in chatService.GetStreamingChatMessageContentsAsync(history, settings, kernel))
            {
                sb.Append(chunk.Content);
                SetFormattedText(sb.ToString());
            }
        }
        catch (Exception ex)
        {
            SetFormattedText($"Error: {ex.Message}");
        }
        finally
        {
            LoadingRing.IsActive = false;
            AnalyzeButton.IsEnabled = true;
        }
    }

    // Parses **bold** markdown into RichTextBlock inlines.
    private void SetFormattedText(string markdown)
    {
        ResultText.Blocks.Clear();
        var paragraph = new Paragraph();

        foreach (var line in markdown.Split('\n'))
        {
            var parts = line.Split("**");
            for (var i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;

                if (i % 2 == 1)
                {
                    var bold = new Bold();
                    bold.Inlines.Add(new Run { Text = parts[i] });
                    paragraph.Inlines.Add(bold);
                }
                else
                {
                    paragraph.Inlines.Add(new Run { Text = parts[i] });
                }
            }
            paragraph.Inlines.Add(new LineBreak());
        }

        ResultText.Blocks.Add(paragraph);
    }

    // SK function invocation filter — fires after each kernel function call.
    private sealed class FunctionCallStatusFilter(Action<string> onInvoked) : IFunctionInvocationFilter
    {
        public async Task OnFunctionInvocationAsync(FunctionInvocationContext context, Func<FunctionInvocationContext, Task> next)
        {
            await next(context);
            onInvoked(context.Function.Name);
        }
    }
}
