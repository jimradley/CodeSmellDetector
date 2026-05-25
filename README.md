# C# Code Smell Detector

A minimal Windows desktop app that uses [Microsoft Semantic Kernel](https://github.com/microsoft/semantic-kernel) and OpenAI GPT-4o to review a C# source file for code smells. Point it at any `.cs` file and get a structured, plain-English code review in seconds.

![C# Code Smell Detector in action](screenshot.png)

---

## What It Does

Paste a `.cs` file path **or a folder path** and click Detect. The agent decides what to do:

- **File path** → reads and reviews it immediately
- **Folder path** → finds the most recently modified `.cs` file in the folder, then reviews it

Results stream into the UI token by token as the agent works.

Findings are grouped under: **Naming**, **Method Design**, **Null Safety**, **Error Handling**, **Structure**.

---

## How the AI Integration Works

```
User submits a file or folder path
        │
        ▼
ChatCompletionAgent receives the request + ChatHistory
        │
        ▼
Agent decides which tools to call (zero or more, in any order):
  ├─ GetLastModifiedFile(folderPath)  — if input is a folder
  ├─ ListCSharpFiles(folderPath)      — to understand project layout
  ├─ GetFileInfo(filePath)            — to fetch line count / modified date
  └─ ReadSourceFile(filePath)         — to fetch the raw C# source
        │
        ▼
Agent analyses the source against the system prompt rules
        │
        ▼
Streaming response rendered token-by-token in the UI
```

The key patterns demonstrated:
- **`IChatCompletionService`** — resolved from the kernel's service container; the correct SK abstraction for driving a conversation programmatically
- **`ChatHistory`** — explicit conversation state; system prompt and user turn added before invocation
- **`ToolCallBehavior.AutoInvokeKernelFunctions`** — kernel handles the full tool-call loop autonomously until the model is satisfied
- **`GetStreamingChatMessageContentsAsync`** — streaming response consumed token-by-token directly in the UI
- **`IFunctionInvocationFilter`** — middleware hook that fires after each kernel function call; used here to surface tool call names in the UI in real time

---

## Tech Stack

| Layer | Technology |
|---|---|
| UI | WinUI 3 (Microsoft.UI.Xaml) |
| App SDK | Windows App SDK 2.0.1 |
| Runtime | .NET 9 |
| AI Orchestration | Microsoft Semantic Kernel 1.75.0 |
| SK pattern | `IChatCompletionService` + `ChatHistory` + streaming |
| Language Model | OpenAI GPT-4o |
| Packaging | Unpackaged exe (x86 / x64 / ARM64) |

---

## Prerequisites

- **Windows 10** (build 17763 / 1809) or **Windows 11**
- **Developer Mode** enabled — *Settings → System → For developers → Developer Mode → On*
- **Windows App SDK runtime** — [download](https://learn.microsoft.com/en-gb/windows/apps/windows-app-sdk/downloads) (install the latest stable x64/x86/ARM64 installer)
- **.NET 9 SDK** — [download](https://dotnet.microsoft.com/download/dotnet/9.0)  
  _or_ **Visual Studio 2022 17.8+** with the "Windows App SDK C# Templates" workload
- An **OpenAI API key** — [platform.openai.com](https://platform.openai.com)

---

## Setup

Set your OpenAI API key as an environment variable. The app reads it at runtime — it is never stored in code or config files.

**PowerShell (current session):**
```powershell
$env:OPENAI_API_KEY = "sk-..."
```

**Permanent (current user):**
```powershell
[System.Environment]::SetEnvironmentVariable("OPENAI_API_KEY", "sk-...", "User")
```

---

## Build & Run

The app runs **unpackaged** (a plain `.exe`), so no MSIX deployment step is needed — it launches directly from the CLI, Visual Studio, or Rider.

```powershell
# Detect your machine's CPU architecture
$Platform = $env:PROCESSOR_ARCHITECTURE   # x64, ARM64, or x86

cd CodeSmellDetector
dotnet run -c Debug -p:Platform=$Platform
```

**From Visual Studio / Rider:** open `SemanticKernel.sln`, select the **Debug | x64** configuration (or x86 / ARM64 to match your machine), and press Run.

---

## Project Structure

```
SemanticKernel/
├── CodeSmellDetector/
│   ├── CodeAnalysisPlugin.cs  # SK plugin — ReadSourceFile, GetLastModifiedFile, ListCSharpFiles, GetFileInfo
│   ├── MainPage.xaml          # UI — path input (file or folder), analyze button, streaming results
│   ├── MainPage.xaml.cs       # IChatCompletionService + ChatHistory + streaming + IFunctionInvocationFilter
│   ├── MainWindow.xaml(.cs)   # App shell
│   ├── App.xaml(.cs)          # Entry point
│   └── CodeSmellDetector.csproj
└── SemanticKernel.sln
```

---

## License

MIT — see [LICENSE](LICENSE) for details.
