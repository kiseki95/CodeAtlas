# CodeAtlas.Web

CodeAtlas のローカル Web プレゼンテーション層です。解析処理は `CodeAtlas.Core` を直接利用し、ブラウザーからソリューション選択、解析設定、進捗確認、結果フォルダー表示を行えます。

## 起動

リポジトリのルートで次を実行します。

```powershell
dotnet run --project CodeAtlas.Web
```

起動後、ブラウザーで `http://localhost:5274` を開きます。サーバーはローカルクライアントからの接続だけを受け付けます。

## 構成

- `Components/Pages/Home.razor`: 解析画面と実行状態
- `Services/SolutionProjectCatalog.cs`: `.sln` 内のプロジェクト一覧取得
- `Services/LocalPathBrowserService.cs`: ローカルファイル／フォルダー選択
- `Services/UserPreferencesService.cs`: 前回設定のローカル保存
- `CodeAtlas.Core`: 解析・エクスポート処理
