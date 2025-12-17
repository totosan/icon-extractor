# icon-extractor

Extract SVG images from draw.io/diagrams.net shape library (`.mxlibrary`) XML files.

## Quick Start

1. **Get your XML files** – Export shape libraries from draw.io or copy `.mxlibrary` XML files to the `artefacts/` folder
2. **Run the tool** – Pass the XML file(s) as argument
3. **Get SVG icons** – Each icon is extracted as a separate `.svg` file in an output folder named after the source file

```
artefacts/007 compute.xml  →  output/007 compute/
                                 ├── 10021-icon-service-Virtual-Machine.svg
                                 ├── 10023-icon-service-Kubernetes-Services.svg
                                 └── ... (40 icons)
```

---

## Choose Your Implementation

This tool is available in two languages. Pick the one that fits your environment:

| Language | Path | Requirements | Jump to |
|----------|------|--------------|---------|
| 🐍 Python | `src/python` | Python 3.10+, [uv](https://docs.astral.sh/uv/) | [Python Setup & Usage](#python) |
| 🔷 C# | `src/csharp` | .NET 9.0+ | [C# Setup & Usage](#c--net) |

> **Note:** Both implementations have identical functionality and CLI interface. Choose based on your preferred runtime.

---

## Python

### Setup

```bash
cd src/python
uv sync
```

### Usage

```bash
uv run icon-extractor [OPTIONS] INPUT...
```

### Examples

```bash
# Single file
uv run icon-extractor "../../artefacts/007 compute.xml" -o ../../output

# Multiple files with glob
uv run icon-extractor "../../artefacts/*.xml" -o ../../output

# Verbose output
uv run icon-extractor -v "../../artefacts/*.xml" -o ../../output
```

---

## C# / .NET

### Setup

```bash
cd src/csharp
dotnet build
```

### Usage

```bash
dotnet run -- [OPTIONS] INPUT...
```

Or from project root:

```bash
dotnet run --project src/csharp -- [OPTIONS] INPUT...
```

### Examples

```bash
# Single file
dotnet run -- "../../artefacts/007 compute.xml" -o ../../output

# Multiple files with glob
dotnet run -- "../../artefacts/*.xml" -o ../../output

# Verbose output
dotnet run -- -v "../../artefacts/*.xml" -o ../../output
```

---

## Options (both implementations)

| Option | Description |
|--------|-------------|
| `-o, --output DIR` | Output directory (default: current directory) |
| `-v, --verbose` | Enable verbose output |
| `-h, --help` | Show help message |

---

## Output Structure

Icons are saved as SVG files in directories named after the source file:

```
output/
└── 007 compute/
    ├── 10021-icon-service-Virtual-Machine.svg
    ├── 10023-icon-service-Kubernetes-Services.svg
    └── ...
```

Existing files are skipped (each icon has a unique ID prefix in its filename).
