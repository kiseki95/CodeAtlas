# CodeAtlas.Web

CodeAtlasのローカルWebプレゼンテーション層です。解析、差分、圧縮、ZIP生成は`CodeAtlas.Core`を利用します。

## 起動

```powershell
dotnet run --project CodeAtlas.Web
```

ブラウザーで`http://localhost:5274/`を開きます。サーバーは同じPCからのループバック接続だけを受け付けます。

## Web UIの機能

- `.sln`／`.slnx`と出力先のローカル選択
- 最近使用したソリューションの履歴
- 解析対象プロジェクトと参照先プロジェクトの選択
- `.gitignore`、機密情報マスク、フォームデザイナの設定
- 全文／レビュー最適化の出力詳細度
- GPT-5.4／GPT-5.5のトークナイザープロファイル選択
- 通常Markdown／圧縮Markdownの選択
- ZIP、進捗、実行ログ、結果フォルダー表示
- ライト／ダークテーマとレスポンシブレイアウト

「AI対象モデル」は「Markdownをトークン圧縮」が有効な場合に選択できます。圧縮が成立した場合は`03_圧縮Markdown`だけを残し、無効時または圧縮条件を満たさない場合は`01_通常Markdown`だけを残します。

前回スナップショットがある場合は差分出力を自動選択し、変更ファイルだけを再解析します。ファイルハッシュキャッシュは解析内容が変わっていないファイルを再利用します。

## 単一EXEの発行

```powershell
dotnet publish CodeAtlas.Web/CodeAtlas.Web.csproj -p:PublishProfile=SingleExe-win-x64
```

成果物は`CodeAtlas.Web/bin/Release/net8.0/win-x64/publish/CodeAtlas.Web.exe`です。.NETランタイムを同梱し、静的ファイルと設定ファイルも単一EXEへ格納します。

## 構成

- `Components/Pages/Home.razor`: 解析画面と実行状態
- `Services/SolutionProjectCatalog.cs`: `.sln`／`.slnx`内のプロジェクト一覧取得
- `Services/LocalPathBrowserService.cs`: ローカルファイル／フォルダー選択
- `Services/UserPreferencesService.cs`: 前回設定のローカル保存
- `CodeAtlas.Core`: 解析、差分、圧縮、エクスポート
