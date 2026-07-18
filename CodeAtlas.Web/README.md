# CodeAtlas.Web

CodeAtlas のローカル Web プレゼンテーション層です。解析処理は `CodeAtlas.Core` を直接利用し、ブラウザーからソリューション選択、解析設定、進捗確認、結果フォルダー表示を行えます。

## 起動

リポジトリのルートで次を実行します。

```powershell
dotnet run --project CodeAtlas.Web
```

起動後、ブラウザーで `http://localhost:5274` を開きます。サーバーはローカルクライアントからの接続だけを受け付けます。

## 単一EXEの発行

Windows x64向けの自己完結型EXEを発行します。.NETランタイムがインストールされていない環境でも実行できます。

```powershell
dotnet publish CodeAtlas.Web/CodeAtlas.Web.csproj -p:PublishProfile=SingleExe-win-x64
```

成果物は `CodeAtlas.Web/bin/Release/net8.0/win-x64/publish/CodeAtlas.Web.exe` です。静的ファイルと設定ファイルもEXEへ格納され、起動時に.NETの一時領域へ展開されます。

## 構成

- `Components/Pages/Home.razor`: 解析画面と実行状態
- `Services/SolutionProjectCatalog.cs`: `.sln` 内のプロジェクト一覧取得
- `Services/LocalPathBrowserService.cs`: ローカルファイル／フォルダー選択
- `Services/UserPreferencesService.cs`: 前回設定のローカル保存
- `CodeAtlas.Core`: 解析・エクスポート処理
