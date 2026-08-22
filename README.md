# CodeAtlas

![.NET](https://img.shields.io/badge/.NET-8%20%7C%204.8-blue)
![License](https://img.shields.io/badge/license-MIT-green) ![AI
Ready](https://img.shields.io/badge/AI-Code%20Review%20Ready-purple)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey)

Analyze .NET solutions and generate **AI-ready structured documentation**.

CodeAtlas is a Roslyn‑powered analysis tool that extracts architecture,
dependencies, and complexity information from a .NET solution and
exports structured Markdown documentation optimized for AI-assisted analysis.

------------------------------------------------------------------------

# 概要 (Overview)

**CodeAtlas** は Roslyn を利用した .NET ソリューション解析ツールです。\
ソリューション構造・依存関係・名前空間・コード複雑度などを解析し、

-   Markdown ドキュメント

を生成します。

ChatGPT や Claude などの
**LLMによるコードレビューを前提とした構造化出力**を提供します。

------------------------------------------------------------------------

# Screenshot / スクリーンショット

![CodeAtlas UI](docs/CodeAtlas_Screenshot.png)

------------------------------------------------------------------------

# Why CodeAtlas?

Large .NET solutions are difficult to review manually.\
CodeAtlas extracts the structure of a codebase and prepares review
materials optimized for AI‑assisted analysis.

Typical use cases:

-   Architecture review
-   Dependency inspection
-   AI‑assisted code analysis
-   Documentation generation

------------------------------------------------------------------------

# なぜ CodeAtlas なのか

大規模な .NET
ソリューションは構造を把握するだけでも大きな負担になります。

CodeAtlas はコードベースの構造を抽出し、
**AIレビューに最適化されたレビュー素材**を生成します。

主な用途

-   アーキテクチャレビュー
-   依存関係分析
-   AIコードレビュー
-   ドキュメント生成

------------------------------------------------------------------------

# Features / 主な機能

## Solution Structure Analysis / ソリューション構造解析

-   Project structure detection
-   Project dependency analysis
-   Namespace relationship analysis
-   Class structure extraction
-   Code complexity indicators

------------------------------------------------------------------------

## Markdown Documentation Generation / Markdownドキュメント生成

Generates documentation including:

-   Solution overview
-   Project dependency graphs
-   Namespace dependency graphs
-   Class relationship graphs

------------------------------------------------------------------------

# Quick Start / クイックスタート

1.  Download the latest release
2.  Launch **CodeAtlas.exe**
3.  Select a `.sln` or `.slnx` file
4.  Choose output directory
5.  Run analysis

------------------------------------------------------------------------

# Example Output / 出力例

    analysis/
     ├ 01_通常Markdown/
     ├ 02_差分レビュー/
     ├ 03_圧縮Markdown/
     ├ 04_解析情報/
     └ 05_ZIPアーカイブ/

------------------------------------------------------------------------

# AI Code Review Workflow

1.  Run CodeAtlas
2.  Generate review ZIP
3.  Upload ZIP to AI
4.  Request code review

Example prompt:

Please review this .NET codebase.

Focus on: - architecture problems - dependency violations - high
complexity code - potential bugs

------------------------------------------------------------------------

# AIコードレビュー手順

1.  CodeAtlas を実行
2.  レビュー用 ZIP を生成
3.  AI にアップロード
4.  コードレビューを依頼

------------------------------------------------------------------------

# Architecture

``` mermaid
flowchart TD
A[Roslyn Analyzer] --> B[SolutionAnalysisResult]
B --> C[MarkdownExporter]
C --> D[OutputCompressionCoordinator]
D --> E[ZipArchiveExporter]
```

Each exporter follows the **single responsibility principle**.

各Exporterは **単一責任原則** に基づいて設計されています。

------------------------------------------------------------------------

# Supported Frameworks / 対応フレームワーク

-   .NET 8
-   .NET Framework 4.8

.NET Framework 4.8は、SDK形式と従来形式のC#プロジェクトを解析できます。従来形式のプロジェクトでは、Visual StudioまたはBuild Toolsと、対象バージョンの.NET Framework Developer Packが必要です。

------------------------------------------------------------------------

# Installation

Clone the repository

git clone https://github.com/kiseki95/CodeAtlas.git

------------------------------------------------------------------------

# License

MIT License

Copyright (c) 2026 Kiseki Watanabe

This project is licensed under the MIT License - see the LICENSE file for details.
