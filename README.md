# CodeAtlas

![.NET](https://img.shields.io/badge/.NET-8%20%7C%204.8-blue)
![License](https://img.shields.io/badge/license-MIT-green)
![AI Ready](https://img.shields.io/badge/AI-Code%20Review%20Ready-purple)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey)

.NETソリューションをローカルで解析し、AIコードレビューへ渡しやすいMarkdownパッケージを生成するツールです。

![CodeAtlas Web UI](docs/CodeAtlas_Screenshot.png)

## 概要

CodeAtlasはRoslynとMSBuild Workspaceを利用して、ソリューション構造、プロジェクト参照、名前空間、型、依存関係、複雑度、リスク情報を抽出します。解析と出力はPC内で完結し、外部サービスへソースコードを送信しません。

主な利用目的は次のとおりです。

- AIによるコードレビュー
- アーキテクチャと依存関係の確認
- 変更ファイル中心の差分レビュー
- 大規模ソリューションの構造把握
- レビュー用MarkdownとZIPの生成

## 対応範囲

| 項目 | 対応内容 |
| --- | --- |
| ソリューション | `.sln`、`.slnx` |
| 言語 | C# |
| プラットフォーム | .NET 8、.NET Framework 4.8 |
| プロジェクト形式 | SDK形式、従来形式の.NET Framework C#プロジェクト |
| プレゼンテーション | ローカルWeb UI、CLI、WinForms |
| OS | Windows x64 |

従来形式の.NET Frameworkプロジェクトを解析する場合は、Visual StudioまたはBuild Toolsと、対象バージョンの.NET Framework Developer Packが必要です。

## 主な機能

### コード解析

- ソリューションとプロジェクト構造の抽出
- プロジェクト参照、名前空間、型、メンバー、依存関係の解析
- 複雑度、リスク理由、DI構成の抽出
- `.gitignore`の適用
- フォームデザイナファイルを含めるか選択
- 対象プロジェクトと参照先プロジェクトの選択

### AIレビュー向け出力

- 通常Markdownとレビュー最適化Markdown
- 前回スナップショットを基準にした差分出力
- 変更ファイル、高リスクコード、DI構成を優先するレビュー最適化
- 空セクション、重複ファイル一覧、冗長な`namespace.graph`と`class.graph`を非出力
- ZIPアーカイブ生成
- 追加レビュー要件の反映

### トークン削減

- GPT-5.4／GPT-5.5をWeb UIまたはCLIから選択
- 選択モデル用のBPEプロファイルでトークン数と圧縮効果を計算
- 現在のGPT-5.4／GPT-5.5プロファイルは`o200k_base`を使用
- 圧縮辞書によるMarkdown置換
- 通常Markdownと圧縮Markdownを混在させず、選択結果だけを保持
- レビュー最適化では低リスクコードをシグネチャ中心に縮約

### 安全性と性能

- IPアドレス、ユーザーID、パスワードなどの機密情報をマスク
- ファイルハッシュによる解析キャッシュ
- 変更ファイルだけを再解析
- 解析とMarkdown出力の制限付き並列処理
- ストリーミング出力によるメモリ使用量の抑制
- 同一出力先への同時実行を直列化

## Web UIのクイックスタート

```powershell
dotnet run --project CodeAtlas.Web
```

ブラウザーで`http://localhost:5274/`を開きます。Webサーバーはループバック接続だけを受け付けます。

1. `.sln`または`.slnx`を選択します。
2. 出力先と対象プロジェクトを指定します。
3. 生成設定、出力詳細度、GPTモデルを選択します。
4. 「解析を実行」を押します。
5. 生成されたMarkdownまたはZIPをAIへ渡します。

Web UIはライト／ダークテーマ、最近使用したソリューション、ローカルパス選択、進捗と実行ログ表示に対応しています。GPTモデルは「Markdownをトークン圧縮」を有効にすると選択できます。

## MSIインストーラー

```powershell
dotnet build CodeAtlas.Installer/CodeAtlas.Installer.wixproj -c Release
```

MSIは`CodeAtlas.Installer/publish/CodeAtlas.msi`へ生成されます。ビルド時にWindows x64向けの自己完結型単一EXEも発行されます。

インストール内容:

- `C:\Program Files\CodeAtlas\CodeAtlas.Web.exe`
- Windowsサービス`CodeAtlasWeb`として自動起動
- `http://localhost:5274/`でWeb UIを公開
- スタートメニューへCodeAtlasリンクを作成
- デスクトップリンクはセットアップ画面で選択
- Web UI、ブラウザータブ、ショートカットに共通アイコンを使用

インストールとアンインストールには管理者権限が必要です。新しいMSIを配布するときは、`CodeAtlas.Installer/CodeAtlas.Installer.wixproj`の`InstallerProductVersion`を上げてください。

## CLI

```text
CodeAtlas.Cli <solution-file> [output-dir] [review-requirements-file] [auto|full|diff] [full|review] [gpt-5.4|gpt-5.5]
```

例:

```powershell
dotnet run --project CodeAtlas.Cli -- .\CodeAtlas.sln .\_llm_dump "" auto review gpt-5.5
```

## 出力構成

```text
output/
├─ AIレビュー用/
│  ├─ 全体解析/
│  └─ 変更差分/          # 差分解析時のみ
├─ 解析管理データ/
└─ ZIPアーカイブ/        # ZIP出力時のみ
```

- AIへ入力する最終成果物は、圧縮の有無にかかわらず`AIレビュー用`へ出力します。
- 通常解析のMarkdownは`AIレビュー用/全体解析`へ出力します。
- 前回スナップショットがある場合だけ、`AIレビュー用/変更差分`へ変更一覧と変更本文を生成します。
- 圧縮時の辞書、説明、マニフェストは`AIレビュー用`直下へ配置します。
- スナップショットは`解析管理データ`で管理します。
- `ZIPアーカイブ`はZIP出力を有効にした場合だけ作成します。
- 解析キャッシュは`%LOCALAPPDATA%\CodeAtlas\analysis-cache`で管理します。

## 出力詳細度

| モード | 内容 |
| --- | --- |
| 全文 | 対象ソースの本文を含む完全なMarkdownを生成 |
| レビュー最適化 | 変更、高リスク、DI構成は全文、それ以外のC#はシグネチャ中心で生成 |

差分レビューに変更本文が含まれる場合、プロジェクトMarkdownでは同じ本文を重複出力せず、差分レビュー側を参照します。

## プロジェクト構成

| プロジェクト | 責務 |
| --- | --- |
| `CodeAtlas.Core` | 解析、キャッシュ、差分、Markdown、圧縮、ZIP |
| `CodeAtlas.Web` | ローカルWeb UI |
| `CodeAtlas.Cli` | コマンドラインUI |
| `CodeAtlas.WinForms` | WinForms UI |
| `CodeAtlas.Core.Tests` | Coreと生成成果物の自動テスト |
| `CodeAtlas.Installer` | Windowsサービスを導入するWiX MSI |

```mermaid
flowchart LR
    UI[Web / CLI / WinForms] --> Core[CodeAtlas.Core]
    Core --> Roslyn[Roslyn / MSBuild Workspace]
    Core --> Cache[File Hash Cache]
    Core --> Markdown[Markdown / Diff Export]
    Markdown --> Compression[Token Compression]
    Compression --> Zip[ZIP Archive]
```

## ビルドとテスト

```powershell
dotnet build CodeAtlas.sln -c Release
dotnet test CodeAtlas.Core.Tests/CodeAtlas.Core.Tests.csproj -c Release
```

Windows x64向け単一EXEだけを発行する場合:

```powershell
dotnet publish CodeAtlas.Web/CodeAtlas.Web.csproj -p:PublishProfile=SingleExe-win-x64
```

成果物は`CodeAtlas.Web/bin/Release/net8.0/win-x64/publish/CodeAtlas.Web.exe`です。

## ライセンス

MIT License

Copyright (c) 2026 Kiseki Watanabe
