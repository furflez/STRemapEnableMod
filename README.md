# STRemapEnableMod

Mod para **Stage Tour** (PC) que libera o remapeamento de controles que o jogo
já tem escondido e faz os esquemas personalizados serem salvos.

*English below.*

## O que faz

O jogo vem com um menu completo de mapeamento de controles, mas o botão que abre
esse menu está desativado. Além disso, os esquemas criados nele nunca são
salvos. Este mod:

- **Ativa o botão "Configuração de controle"** na tela inicial.
- **Salva os esquemas personalizados** criados no menu (criar cópia, editar
  botões, renomear, excluir) e os carrega toda vez que o jogo abre.
- **Mostra os esquemas personalizados em Controles/Dispositivo**, no painel do
  jogador (Start), para escolher no seu perfil. A escolha fica salva.
- Mostra o nome que você digitou, em vez de `Input.ControlScheme.<nome>`.

Os esquemas padrão do jogo continuam somente leitura. Para personalizar um deles,
use **Criar cópia** e edite a cópia.

## Requisitos

Stage Tour para Windows (testado na build Unity 6000.3.19f1). O zip já inclui
o carregador de mods [BepInEx 6 IL2CPP](https://github.com/BepInEx/BepInEx)
(build 793). Não precisa instalar mais nada.

## Instalação

1. Baixe `STRemapEnableMod-v1.0.0.zip` na página de Releases.
2. Extraia tudo na pasta do jogo, onde fica o `StageTour.exe`.
3. Abra o jogo. Na primeira vez ele demora um ou dois minutos a mais, enquanto
   o BepInEx prepara os arquivos dele. É normal.

Se você já usa BepInEx 6 IL2CPP, pode copiar só a pasta
`BepInEx\plugins\STRemapEnableMod`.

## Como usar

1. Na tela inicial, selecione **Configuração de controle**.
2. Aperte um botão no controle que você quer configurar.
3. **Trocar esquema de controle** → escolha um esquema padrão → **Criar cópia** e dê um nome.
4. Escolha um conjunto de ações (Guitarra, Menu, Bateria...), selecione uma ação
   e aperte o botão novo. As mudanças são salvas na hora.
5. No jogo, aperte Start → **Controles/Dispositivo** e escolha o seu esquema.

Os esquemas ficam em
`%USERPROFILE%\AppData\LocalLow\RedOctane Games\Stage Tour\release\save\custom_control_schemes.json`
(com backup automático em `.bak`).

## Desinstalar

Apague `BepInEx\plugins\STRemapEnableMod`. Para tirar o BepInEx também, apague
`BepInEx\`, `dotnet\`, `winhttp.dll`, `doorstop_config.ini` e `.doorstop_version`.
Os arquivos do jogo não são alterados.

## Compilar

Requer o [.NET SDK](https://dotnet.microsoft.com/download) 6 ou mais recente, e o jogo
com BepInEx 6 IL2CPP instalado e aberto ao menos uma vez. A compilação usa os
assemblies de interop que o BepInEx gera em `BepInEx\interop`, e eles não podem
ser distribuídos.

```powershell
.\build.ps1 -GameDir "C:\caminho\para\Stage Tour"           # gera dist\STRemapEnableMod-v<versão>.zip
.\build.ps1 -GameDir "C:\caminho\para\Stage Tour" -Install  # e instala no jogo
```

Ou só o DLL: `dotnet build src -c Release -p:GameDir="C:\caminho\para\Stage Tour"`.

## Como funciona

- `MenuButtonPatches`: quando a página `SplashScreen` é ativada, liga o objeto
  `Controls Button`, que já abre a página `BindingsMenu` do jogo.
- `SchemePatches` / `SchemeStore`: o jogo guarda os esquemas no `InputActionAsset`
  do Unity Input System de cada jogador. O mod grava os esquemas personalizados
  (e os bindings do grupo de cada um) no formato JSON nativo do Unity e os injeta
  em cada `PlayerActions` criado (`PopulateActions`). Exclusões e renomeações são
  capturadas em `DeleteControlScheme` e `RenameControlScheme`.
- `SchemeNamePatches`: devolve o nome do esquema quando não existe tradução para
  `Input.ControlScheme.<nome>`.

## Licença

MIT, veja `LICENSE`. O BepInEx incluído no zip tem licença própria (LGPL), veja
`THIRD-PARTY-NOTICES.md`.

## Aviso

Projeto de fãs, sem relação com a RedOctane Games. Use por sua conta e risco.
Uma atualização do jogo pode quebrar o mod.

---

## English

Mod for **Stage Tour** (PC) that unlocks the game's hidden control remapping and
makes custom control schemes persist.

- Enables the hidden **Control Configuration** button on the title screen.
- Saves custom schemes made in that menu (copy, rebind, rename, delete) and loads
  them on startup.
- Custom schemes appear under **Controls/Device** in the player panel (Start) and
  the per-profile choice is remembered.
- Shows the typed name instead of `Input.ControlScheme.<name>`.

**Install:** extract `STRemapEnableMod-v1.0.0.zip` into the game folder (next to
`StageTour.exe`). BepInEx 6 IL2CPP is bundled. The first launch takes a minute
or two longer while BepInEx sets itself up.

**Use:** title screen → Control Configuration → pick your device → Change Control
Scheme → choose a built-in scheme → Create Copy → rebind actions. In game, press
Start → Controls/Device and select your scheme.

**Build:** `.\build.ps1 -GameDir "C:\path\to\Stage Tour"` (needs the .NET SDK and
the game with BepInEx 6 IL2CPP launched once, for the interop assemblies).

MIT licensed; bundled BepInEx keeps its own licenses (see
`THIRD-PARTY-NOTICES.md`). Fan project, not affiliated with RedOctane Games.
