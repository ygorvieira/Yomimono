# Yomimono

Conversor de PDF para EPUB 3.2, desenvolvido em .NET 10.

## Uso

```bash
dotnet run --project src/Yomimono.Cli -- input.pdf output.epub
```

Se `output.epub` for omitido, o arquivo será salvo como `input.epub`.

## Arquitetura

```
┌─────────────┐   ┌───────────────┐   ┌────────────┐   ┌────────────┐
│ PdfPigReader │ → │ContentAnalyzer│ → │EpubBuilder  │ → │EpubWriter   │
│ (IPdfReader) │   │(IContentAn.)  │   │(IEpubBldr)  │   │(IEpubWrtr)  │
└─────────────┘   └───────────────┘   └────────────┘   └────────────┘
        ↓                ↓                  ↓                ↓
   RawDocument     StructuredDoc        EpubDoc         .epub file
```

Pipeline de 4 etapas, cada uma com interface própria para testes isolados e substituição de implementações.

## Tecnologias

- .NET 10
- [PdfPig](https://github.com/UglyToad/PdfPig) 0.1.14 (leitura de PDF)
- EPUB 3.2 (OCF, OPF, XHTML + CSS)
- xUnit, NSubstitute, Shouldly (testes)

## Estrutura do Projeto

```
src/
├── Yomimono.Core/        – Modelos, interfaces e lógica central (zero dependências externas)
│   ├── Models/            – DocumentMetadata, ContentBlock, RawPage, Chapter, etc. (record types)
│   ├── Interfaces/        – IPdfReader, IContentAnalyzer, IEpubBuilder, IEpubWriter
│   ├── Services/          – ConversionOrchestrator (coordena o pipeline)
│   ├── Analysis/          – ContentAnalyzer (heurísticas para detectar capítulos)
│   └── Epub/              – EpubBuilder e EpubWriter (geração do EPUB 3.2)
├── Yomimono.PdfReader/    – Implementação do leitor de PDF com PdfPig
└── Yomimono.Cli/          – Interface de linha de comando com DI
tests/
└── Yomimono.Tests/        – Testes unitários com xUnit
```

## Princípios de Design

- **Imutabilidade**: modelos como `record` types eliminam mutação acidental
- **SRP**: cada classe tem uma única responsabilidade
- **Complexidade ciclomática baixa**: máximo 15 linhas por método, no máximo 2 níveis de aninhamento
- **Complexidade ciclomática baixa**: guard clauses, switch expressions, pattern matching
- **Testabilidade**: todas as dependências são injetadas por interface

## Licença

MIT
