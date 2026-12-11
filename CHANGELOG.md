# Changelog

## [1.0.0] - 2026-12-11

Primeira versão / First release.

- Um único zip com o BepInEx 6 IL2CPP (build 793) embutido: é só extrair na
  pasta do jogo.
  Single zip with BepInEx 6 IL2CPP (build 793) bundled: just extract it into the
  game folder.
- Ativa o botão escondido **Configuração de controle** na tela inicial, que abre o
  menu de mapeamento que já existe no jogo.
  Enables the hidden **Control Configuration** button on the title screen, which
  opens the game's built-in bindings menu.
- Esquemas personalizados (criar, copiar, editar, renomear, excluir) agora são
  salvos em `custom_control_schemes.json` e carregados ao iniciar o jogo.
  Custom schemes (create, copy, edit, rename, delete) are saved to
  `custom_control_schemes.json` and loaded on startup.
- Esquemas personalizados aparecem em **Controles/Dispositivo** e podem ser
  escolhidos no perfil do jogador; a escolha é lembrada.
  Custom schemes show up under **Controls/Device** and can be picked per profile;
  the choice is remembered.
- Os nomes de esquemas personalizados aparecem como foram digitados, em vez da
  chave de tradução `Input.ControlScheme.<nome>`.
  Custom scheme names are shown as typed instead of the raw
  `Input.ControlScheme.<name>` localization key.
