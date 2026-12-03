# ⛵ Spices Path

> Runner naval arcade em pixel art feito em uma **game jam de uma semana**. Guie seu navio pela Rota das Especiarias, desvie de rochedos, afunde ondas de piratas e, no pôr do sol, enfrente o **Galeão Pirata** para concluir a viagem!

<!-- TODO: troque pela captura do jogo (grave um GIF curto e salve em docs/gameplay.gif) -->
<!-- ![Gameplay do Spices Path](docs/gameplay.gif) -->

**🎮 Jogue agora:** <!-- TODO: link do itch.io --> _em breve no itch.io_

---

## 🕹️ Como jogar

O navio avança sozinho por **4 faixas** no mar. Você só decide **para que faixa ir** e **quando atirar**.

| Ação | Teclado | Mouse | Controle |
|---|---|---|---|
| Trocar de faixa | `A` / `D` ou `←` / `→` | — | Analógico / D-pad |
| Atirar | `Espaço`, `W` ou `↑` | Botão esquerdo | `A` / `✕` ou gatilho direito |
| Recarregar | `R` | — | `X` / `□` |
| Pausar | `Esc` ou `P` | — | `Start` |

### Regras
- 🛡️ **Escudos são suas vidas.** Encostar em um rochedo ou levar um tiro custa um escudo. Você começa com **3**.
- 🪨 **Rochedos são indestrutíveis.** A única saída é desviar.
- 🚢 **Piratas vêm em ondas.** Um **"!"** na borda da tela mostra por onde cada um vai entrar. Eles chegam em faixas e distâncias diferentes, então desviar de um costuma deixar você ao lado de outro. Fique alinhado e acerte **3 tiros** para afundar cada pirata.
- 🔴 **Bordada:** quando um pirata chega ao seu lado, as faixas vizinhas piscam em vermelho e logo depois são atingidas pelos canhões dele. Ainda dá tempo de sair.
- 💥 **Munição limitada:** 6 balas e 2 segundos para recarregar. Atirar sem pensar deixa você desarmado na hora errada.
- 🏁 Leve o navio até a bandeira da **barra de progresso**.

### As duas fases
| | 🌊 Fase 1: Mar aberto | 🌅 Fase 2: Pôr do sol |
|---|---|---|
| **Dificuldade** | Começa leve e sobe até o nível Normal | Começa no Normal e sobe até o Difícil |
| **Escudos** | 3 | Os que você trouxe **+2**, até **5** |
| **Fim da fase** | Chegar na bandeira | Afundar o **Galeão Pirata** |

### 🏴‍☠️ O boss: Galeão Pirata
Na bandeira da fase 2, os rochedos e piratas param e o galeão surge da neblina. A câmera se afasta e a barra de vida dele aparece no topo da tela.
- Ele fica **sempre à sua frente** e **troca de faixa**, às vezes indo para a sua.
- **Bala reta:** a faixa dele pisca em vermelho e então sai uma bala de canhão pela faixa. Para acertar o galeão você precisa estar na faixa dele, e sair na hora do tiro.
- Com **metade** e com **um quarto** da vida, ele chama **piratas de reforço**. Ferido, ele também atira e se move mais rápido.

---

## ✨ Destaques técnicos

Feito em **Unity 6 (URP)** com o **novo Input System**. Todo o código está em C#, em `Assets/_Project/Scripts`.

- **Movimento em faixas com inércia.** A troca de faixa usa `SmoothDamp`, e o modelo inclina (roll/yaw) conforme a velocidade lateral.
- **Pixel art 2D num mundo 3D.** Os sprites isométricos da equipe de arte viram *billboards* (`SpriteBillboard`) que sempre encaram a câmera em perspectiva. A cada frame, a imagem gira para a quilha desenhada (linha 2:1) seguir a direção da faixa na tela, e o centro do casco fica exatamente sobre a posição lógica.
- **Shaders próprios em URP (HLSL).**
  - `IsoOceanTiles` monta o mar com os tiles isométricos animados: converte cada ponto do plano 3D no pixel do losango, sem converter nenhuma imagem.
  - `PixelSprite` faz o recorte do fundo, recebe a neblina e pinta o flash branco de impacto.
  - Uma cor global "tinge" o mundo para o pôr do sol.
- **Fases dirigidas por dados.** As duas fases usam a **mesma cena**. Cada uma é um `ScriptableObject` (`LevelDefinition`) com duração, clima, vidas, boss e o par de perfis de dificuldade (`DifficultyProfile`) que ela mistura ao longo de uma `AnimationCurve`. Uma fase nova é só mais um arquivo de dados.
- **Boss com máquina de estados.** O `BossShip` passa por chegada, luta e naufrágio. A luta alterna troca de faixa, aviso e tiro, chama reforços por limiares de vida e entra em modo "fúria".
- **Ondas e spawn justo.** Inimigos vêm em ondas escalonadas e só nascem em faixas sem rochedos visíveis no caminho. O spawner checa a visibilidade na câmera e a neblina, e reserva a faixa.
- **Object pooling.** Rochedos e balas de canhão usam `UnityEngine.Pool.ObjectPool`, então não há `Instantiate`/`Destroy` constante durante o jogo.
- **Game feel.** O impacto pisca o corpo em branco, faz *squash*, aplica *hit-stop* (congelamento rápido do tempo) e treme a câmera.
- **Combate por interface.** `IDamageable` e `Team` deixam o mesmo projétil servir ao jogador e aos inimigos sem *friendly fire*.
- **Lógica separada da arte.** Cada objeto tem uma raiz de lógica e um filho visual (`Model`), e `UnityEvent`s servem de ganchos para efeitos e sons. Assim a equipe de arte troca os modelos sem mexer no código.
- **Ferramentas de editor.** Pelo menu `Vasco`:
  - Um clique monta a fase e o menu (`GreyboxBuilder`).
  - Outro gera as builds de Windows e WebGL (`BuildTools`).
  - Dois `AssetPostprocessor` configuram sozinhos o que a equipe de arte e de som entrega. A pixel art recebe filtro Point e fica sem compressão; as músicas ficam comprimidas e carregam em segundo plano.

### Estrutura
```
Assets/_Project/
├── Art/          Pixel art: UI/HUD e mundo (navios, rochedo, tiles do oceano)
├── Audio/        Trilhas sonoras
├── Data/         Fases (Level_1, Level_2) e perfis de dificuldade
├── Materials/    Materiais dos sprites, do oceano e das faixas
├── Prefabs/      Rochedo, pirata, galeão (boss) e balas de canhão
├── Scenes/       MainMenu e Greybox_Lanes (a mesma cena para as duas fases)
├── Shaders/      PixelSprite, IsoOceanTiles, LaneLine
└── Scripts/
    ├── Player/       Movimento, vida, tiro
    ├── Enemies/      Pirata, galeão (boss) e spawner de ondas
    ├── Obstacles/    Rochedos e spawner
    ├── Combat/       IDamageable, projéteis
    ├── Feedback/     Hit flash, hit-stop
    ├── Camera/       Seguir, tremor, enquadramento do boss, visibilidade
    ├── Visual/       Billboard dos sprites
    ├── Environment/  Oceano que acompanha o navio, faixas que piscam
    ├── Level/        Fases, fluxo, pausa, dificuldade
    ├── Audio/        Música com fade-in
    ├── UI/           HUD (escudos, munição, alerta, progresso, vida do boss) e menus
    └── Editor/       Ferramentas de build, montagem de cena e importação de arte/som
```

---

## 🛠️ Como abrir o projeto

1. Instale a **Unity 6000.6.7f1** pelo Unity Hub.
2. Clone o repositório:
   ```bash
   git clone https://github.com/Briell-Vittu/spices-path.git
   ```
3. No Unity Hub, clique em **Add → Add project from disk** e escolha a pasta clonada. A primeira abertura demora, porque a Unity gera a pasta `Library`.
4. Abra `Assets/_Project/Scenes/MainMenu` e aperte **Play**.

- **Testar a fase 2 direto:** no menu, durante o Play, aperte **F2**. O atalho só existe no editor.
- **Gerar o executável:** use o menu **Vasco → Build → Windows**.

---

## 👥 Equipe

<!-- TODO: acrescentar links (LinkedIn / itch / ArtStation) de cada um -->
Grupo 7 da Week Jam IPCA, com alunos de DJD e MDM.

| Função | Quem | Curso |
|---|---|---|
| Programação e mecânicas | Victor Gabriel Ferreira ([@Briell-Vittu](https://github.com/Briell-Vittu)) | DJD |
| Arte | Andrey L. Martins · João Victor Farias | DJD |
| Som | Caleb Bragança | DJD |
| Equipe de MDM | Roman Bezuglyy · Lara Oliveira · Luana Mourão · Lara Ferreira | MDM |

Feito na Week Jam IPCA 2026, de 27/11 a 04/12/2026, com o tema *Lendas ou eventos históricos da cultura portuguesa*.
