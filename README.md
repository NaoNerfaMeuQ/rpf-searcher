# RPF Searcher

Leitor e buscador leve para arquivos `.rpf` (Windows Forms + utilitários Python de extração/busca em blocos zlib).

## Recursos

- **App Desktop (`Program.cs`):**
  - Escaneamento recursivo de pastas, subpastas e `.rpf` aninhados (`RPF7`, com detecção de cabeçalho `RPF2`–`RPF9`).
  - Painel lateral listando todos os `.rpf` encontrados e filtro instantâneo por nome, caminho e extensão.
  - Busca com múltiplos termos (`espaço` = **E**, `|` ou `,` = **OU**).
  - Extração de arquivos, pré-visualização de texto/XML, cópia de caminhos e exportação `.txt`/`.csv`.
- **Utilitários Python (`tools/`):**
  - `tools/rpf_zlib_extract.py`: extrai blocos zlib legíveis (XML/texto) de um `.rpf`.
  - `tools/search_text.py`: pesquisa termos em todos os arquivos extraídos.

## Como compilar o app Windows

Requer apenas Windows (.NET Framework 4.x `csc.exe`) e a pasta do [CodeWalker](https://github.com/dexyfex/CodeWalker) contendo `CodeWalker.Core.dll`:

```powershell
.\build.ps1 -CodeWalkerDir "C:\caminho\para\CodeWalker"
```

O executável será gerado em `dist\RPFSearcher.exe`.

## Uso dos scripts Python

```powershell
python tools/rpf_zlib_extract.py "caminho\arquivo.rpf" ".\extracted"
python tools/search_text.py ".\extracted" termo1 termo2
```
