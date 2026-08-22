# CodeAtlas.Installer

CodeAtlas.WebをWindowsサービスとしてインストールする、Windows x64向けMSIプロジェクトです。

## ビルド

リポジトリのルートで次を実行します。

```powershell
dotnet build CodeAtlas.Installer/CodeAtlas.Installer.wixproj -c Release
```

`CodeAtlas.Web`の自己完結型単一EXE発行もビルド内で実行されます。MSIは`CodeAtlas.Installer/publish/CodeAtlas.msi`へ出力されます。
新しいMSIを配布するときは`InstallerProductVersion`を上げてください。新しいバージョンのインストール時に、既存のWebアプリケーションとサービスが置き換えられます。

## インストール内容

- インストール先: `C:\Program Files\CodeAtlas`
- Windowsサービス名: `CodeAtlasWeb`
- スタートアップ: 自動
- URL: `http://localhost:5274/`
- デスクトップ: セットアップ画面で選択した場合に`CodeAtlas.url`を作成
- スタートメニュー: `CodeAtlas/CodeAtlas.url`を常に作成
- ショートカットアイコン: Webヘッダーおよびタブと同じCodeAtlasアイコン

MSIのインストールとアンインストールには管理者権限が必要です。
