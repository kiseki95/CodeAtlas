# CodeAtlas.Installer

CodeAtlas.WebをWindowsサービスとしてインストールする、Windows x64向けMSIプロジェクトです。

## ビルド

リポジトリのルートで次を実行します。

```powershell
dotnet build CodeAtlas.Installer/CodeAtlas.Installer.wixproj -c Release
```

`CodeAtlas.Web`の自己完結型単一EXE発行もビルド内で実行されます。MSIは`CodeAtlas.Installer/bin/Release/CodeAtlas.msi`へ出力されます。

## インストール内容

- インストール先: `C:\Program Files\CodeAtlas`
- Windowsサービス名: `CodeAtlasWeb`
- スタートアップ: 自動
- URL: `http://localhost:5274/`
- デスクトップ: `CodeAtlas.url`

MSIのインストールとアンインストールには管理者権限が必要です。
