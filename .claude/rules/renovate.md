---
paths:
  - renovate.json
  - .github/workflows/**
  - .devcontainer/*.sh
  - .devcontainer/devcontainer.json
---

# Renovate

- Renovate が更新するのは、このリポジトリ自身の依存関係（`.github/workflows/` の action、devcontainer のベース イメージ、`.devcontainer/*.sh` のツール、`dev/` の下のプロジェクトと `plugins/roslyn-analyzer/tools/` のツールが使う NuGet パッケージと .NET SDK）だけにする。
- プラグインが配る雛形（`plugins/` の下の `assets/`）のバージョンは、プラグインの側で決めるので、Renovate には更新させない。多くはプレースホルダーにしておき、スキルが実行時に調べて書き込む。
- Renovate は、ファイルの名前や場所で更新の対象を探す。雛形を足すときは、対象になる名前（`global.json` など）を避ける。`.props` は対象になるが、バージョンを書かなければ更新されるものが無いので、名前を変えなくてよい。
