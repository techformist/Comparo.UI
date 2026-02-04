# Comparo.UI

This is the Avalonia-based UI for Comparo, a powerful file comparison tool that uses advanced diffing algorithms to compare text files side-by-side.

## Features

- Side-by-side file comparison
- Support for various file types (text, JSON, XML)
- Syntax highlighting
- Inline diff rendering
- Semantic diffing for structured data
- Reordered diff detection
- Find and go-to-line functionality
- Customizable settings

## Prerequisites

- .NET 10.0 SDK
- Avalonia UI framework (included via NuGet)

## Setup

This project depends on the Comparo core library, which is in a separate repository.

1. Clone both repositories into sibling directories:
   ```
   git clone https://github.com/techformist/Comparo.UI
   git clone https://github.com/techformist/Comparo
   ```
   Your directory structure should look like:
   ```
   parent-directory/
     ├── Comparo/
     │   └── Comparo.Core/
     └── Comparo.UI/
         └── Comparo.UI.Avalonia/
   ```

2. Navigate to the Comparo.UI directory and restore dependencies:
   ```
   cd Comparo.UI
   dotnet restore
   ```

## Building and Running

1. Build the project:
   ```
   dotnet build
   ```

2. Run the application:
   ```
   dotnet run --project Comparo.UI.Avalonia/Comparo.UI.Avalonia.csproj
   ```

## Project Structure

- `Comparo.UI.Avalonia/` - Main Avalonia application
  - `ViewModels/` - MVVM view models
  - `Views/` - XAML views
  - `Rendering/` - Diff rendering components
  - `Controls/` - Custom UI controls
  - `Highlighting/` - Syntax highlighting logic

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Submit a pull request

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.