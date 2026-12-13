# Punkim External — Among Us

Painel externo **somente leitura** para Among Us no Windows x64, reconstruído em **C# / .NET Framework 4.8 / WinForms**.

![Painel Punkim External](docs/preview.png)

> **Build alvo:** `26576233 / IL2CPP v31`
> **GameAssembly.dll esperado (SHA-256):** `31042596E987D00A8A2F1E14A74EFF3F78ADC7852A0AB222D733340B833AA7F1`
> **Release:** [v2.0.0](https://github.com/nohalofyt/punkim-external-among-us/releases/latest)

O programa usa apenas `OpenProcess` + `ReadProcessMemory` + `VirtualQuery`. Ele **não injeta DLL**, **não altera a memória** e **não envia comandos** para o jogo ou para o servidor.

---

## Recursos

### Jogadores
- Nome, ID, cor, função, time e status (vivo, morto, ejetado, desconectado).
- Busca por nome, ID, cor ou função.
- Filtros: só impostores, mostrar mortos, mostrar desconectados, ocultar função desconhecida.
- Ordenação por equipe, nome, ID, cor ou status.
- Lista virtualizada para não travar em salas cheias.
- Exportar CSV e copiar lista para a área de transferência.

### Eventos
- Entrou, saiu, morreu, foi ejetado, desconectou.
- Reunião convocada, fim de partida.
- Função revelada e impostor revelado.
- Histórico com horário, copiar e limpar.
- Alertas opcionais de reunião e de morte de impostor.

### Webhook do Discord
- URL configurável, com validação de host do Discord.
- Botão **Testar**, **Salvar** e **Enviar agora** (`F8`).
- Envio automático por intervalo (a partir de 5 s).
- Envio ao mudar de fase da partida.
- Opções: incluir eventos, incluir mortos, enviar só em partida.
- Nome do webhook personalizável.
- Modo streamer mascara os nomes também no payload.
- Envio assíncrono; a interface não trava.

### Interface e ajustes
- Sempre no topo (`F9`), opacidade ajustável, modo streamer.
- Ocultar/mostrar com `Insert`; minimizar para a bandeja.
- Reconectar ao jogo, copiar diagnóstico, abrir pasta de configuração.
- Posição e preferências salvas em `%APPDATA%\PunkimExternal\config.json`.
- Splash e ícone próprios; painel redimensionável.

| Jogadores (dados de teste) | Eventos |
| --- | --- |
| ![Jogadores](docs/players-exemplo.png) | ![Eventos](docs/eventos.png) |

| Webhook | Ajustes |
| --- | --- |
| ![Webhook](docs/webhook.png) | ![Ajustes](docs/ajustes.png) |

---

## Como usar

### Opção 1 — Release pronta

1. Baixe o zip em [Releases](https://github.com/nohalofyt/punkim-external-among-us/releases/latest).
2. Extraia em uma pasta de sua preferência.
3. Abra o **Among Us** (o painel também pode ser aberto antes; ele reconecta sozinho).
4. Execute **`Abrir painel.cmd`**.

O `.cmd` inicia o painel pelo PowerShell em memória e fecha o console sozinho. Ele não deixa terminal aberto e evita o bloqueio do **Smart App Control** para executáveis novos sem assinatura digital.

> O `.exe` direto pode ser bloqueado pelo Smart App Control com a mensagem *“Uma política de Controle de Aplicativo bloqueou este arquivo”*. Isso acontece por falta de reputação/assinatura, não por o programa fazer algo escondido. Use o `.cmd` ou compile você mesmo.

Se você abrir o atalho/`.cmd` duas vezes, continua existindo **um único painel**: a segunda execução apenas traz a janela existente para frente.

### Opção 2 — Compilar

Requisitos: Windows 10/11 x64, [.NET SDK 8+](https://dotnet.microsoft.com/download) e .NET Framework 4.8.

```powershell
dotnet build PunkimExternal.csproj -c Release
```

O projeto baixa automaticamente o pacote `Microsoft.NETFramework.ReferenceAssemblies` e gera:

```text
bin\Release\net48\punkim external among us.exe
```

O alvo é `x64`; não compile como `AnyCPU`/`x86`.

---

## Atalhos

| Tecla | Ação |
| --- | --- |
| `Insert` | Mostra / oculta o painel |
| `F8` | Envia o webhook agora |
| `F9` | Alterna “sempre no topo” |
| `X` | Oculta o painel (volta com `Insert`) |
| `Sair` | Fecha o programa de verdade |

---

## Webhook e privacidade

- A URL fica salva **somente neste PC**, em `%APPDATA%\PunkimExternal\config.json`.
- Nenhuma URL de webhook está embutida no código ou neste repositório.
- O programa só faz conexão de rede quando você testa ou envia o webhook.
- Qualquer pessoa com a URL do webhook pode postar mensagens nela; não compartilhe.
- O Discord limita webhooks a aproximadamente 30 mensagens por minuto. O envio automático mínimo é de 5 segundos.

---

## Limite real: nível, inventário e banimento

Este projeto é um **leitor externo**. Ele não altera nível, XP, moedas, inventário nem bane jogadores.

Esses dados são autoritativos no **servidor** e não existem como campos editáveis na memória do cliente. Para alterá-los seria necessário injeção interna, um cliente de rede modificado ou acesso ao servidor — outra arquitetura, fora do escopo deste repositório. Nenhum offset falso foi inventado para simular essas funções.

O que o painel faz é ler o estado que o próprio cliente já recebeu: jogadores, funções, mortes, reuniões e eventos.

---

## Estrutura

```text
PunkimExternal/
├─ *.cs                  Código-fonte (leitor, UI, controles, webhook)
├─ PunkimExternal.csproj Projeto net48 x64
├─ app.ico               Ícone
├─ app.manifest          Manifesto asInvoker
├─ splash.jpg            Imagem de fundo embutida
├─ docs/                 Capturas usadas no README
└─ dist/
   ├─ punkim external among us.exe
   ├─ Abrir painel.cmd
   ├─ run.ps1
   └─ LEIA-ME.txt
```

### Offsets principais

Todos os offsets e RVAs estão em `GameOffsets.cs`, recuperados do build `26576233 / IL2CPP v31`. O leitor valida o SHA-256 do `GameAssembly.dll` antes de ler. Se o jogo atualizar, os offsets podem parar de funcionar até serem recuperados novamente.

---

## Testes realizados

- Compilação Release: **0 avisos, 0 erros**.
- Interface aberta e capturada nas 4 abas em `520x820` e no tamanho mínimo `500x700`.
- Validação offline do payload do webhook: JSON, máscara de nomes, lista com 25 jogadores e rejeição de URL inválida.
- Launcher por PowerShell testado; duas execuções mantêm apenas um painel e nenhum processo fica sobrando.
- **Não houve teste em partida real** neste ambiente, porque o jogo não está instalado. A leitura em jogo depende do build exato e de o processo estar aberto.

Hash SHA-256 do executável da release v2.0.0:

```text
FC4707F98C46BB1F0192CFB9FB4B627FC6A004C0D6AD7ED2CD96A50998D03977
```

---

## Aviso

Projeto publicado para estudo de engenharia reversa, leitura de memória e desenvolvimento WinForms. Use apenas em lobbies privados ou em ambientes seus. Não é afiliado à Innersloth nem ao Discord. Among Us e suas marcas pertencem aos seus respectivos donos.

O executável não é assinado digitalmente e lê memória de outro processo; alguns antivírus podem sinalizá-lo como suspeito. Se preferir, compile o código-fonte você mesmo e confira cada linha.
