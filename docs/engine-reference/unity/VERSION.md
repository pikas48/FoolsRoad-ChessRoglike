# Unity — Version Reference

| Field | Value |
|-------|-------|
| **Engine Version** | Unity 2021.3.45f2 |
| **Project Pinned** | 2026-04-09 |
| **LLM Knowledge Cutoff** | May 2025 |
| **Risk Level** | LOW — Unity 2021.3 LTS is well within LLM training data |

## Note

Unity 2021.3 LTS is a mature, stable release with extensive training data coverage.
Engine reference docs are minimal — run `/setup-engine refresh` at any time to
populate full reference docs if agents suggest incorrect APIs.

## Key Facts About This Version

- **LTS Release**: Unity 2021.3 is a Long-Term Support release (support through mid-2024+)
- **Render Pipeline**: Built-in Render Pipeline (not URP/HDRP)
- **C# Version**: C# 9 (via .NET Standard 2.1)
- **Unity Test Framework**: 1.x (NUnit-based, EditMode + PlayMode tests)
- **TextMeshPro**: 3.0.6 (bundled, stable)
- **Cinemachine**: 2.10.3

## Migration Note

If upgrading to Unity 6 (6000.x) in the future, run `/setup-engine upgrade 2021.3.45f2 6000.x`
to get a pre-upgrade audit and migration guide.
