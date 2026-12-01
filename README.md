# ⛵ Spices Path

> Runner naval arcade feito em uma **game jam de uma semana**. Guie seu navio pela Rota das Especiarias, desvie de rochedos, afunde navios inimigos antes que eles abram fogo e chegue ao fim da rota!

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
- ❤️ **3 vidas.** Encostar em um rochedo ou levar um tiro custa uma vida.
- 🪨 **Rochedos são indestrutíveis.** A única saída é desviar.
- 🚢 **Navios inimigos** descem pela faixa na sua direção. Fique alinhado e acerte **3 tiros** para afundá-los. Se eles chegarem ao seu lado, um **"!"** avisa que vem uma **bordada de canhões**, e ainda dá tempo de desviar.
- 💥 **Munição limitada:** 6 balas e 2 segundos para recarregar. Atirar sem pensar deixa você desarmado na hora errada.
- 🏁 Complete a **barra de progresso** até o fim da rota para vencer.
- Três dificuldades: **Fácil**, **Normal** e **Difícil**.

---

## ✨ Destaques técnicos

Feito em **Unity 6 (URP)** com o **novo Input System**. Todo o código está em C#, em `Assets/_Project/Scripts`.

- **Movimento em faixas com inércia.** A troca de faixa usa `SmoothDamp`, e o modelo inclina (roll/yaw) conforme a velocidade lateral.
- **Object pooling.** Rochedos e balas de canhão usam `UnityEngine.Pool.ObjectPool`, então não há `Instantiate`/`Destroy` durante o jogo.
- **Dificuldade dirigida por dados.** Cada nível é um `ScriptableObject` (`DifficultyProfile`), e uma `AnimationCurve` aumenta a pressão conforme o progresso.
- **Spawn justo.** Inimigos só aparecem em faixas sem rochedos visíveis no caminho. Para isso, o spawner checa a visibilidade na câmera e a neblina, e reserva a faixa.
- **Game feel.** O impacto pisca o corpo em branco, faz *squash*, aplica *hit-stop* (congelamento rápido do tempo) e treme a câmera.
- **Combate por interface.** `IDamageable` e `Team` deixam o mesmo projétil servir ao jogador e aos inimigos sem *friendly fire*.
- **Lógica separada da arte.** Cada objeto tem uma raiz de lógica e um filho visual (`Model`), e `UnityEvent`s servem de ganchos para efeitos e sons. Assim a equipe de arte troca os modelos sem mexer no código.
- **Ferramentas de editor.** Pelo menu `Vasco`:
  - Um clique monta a fase e o menu (`GreyboxBuilder`).
  - Outro gera as builds de Windows e WebGL (`BuildTools`).
  - Um `AssetPostprocessor` configura a pixel art automaticamente: filtro Point, sem compressão.

### Estrutura
```
Assets/_Project/
├── Art/          Sprites de UI e HUD (pixel art)
├── Data/         Perfis de dificuldade (Fácil, Normal, Difícil)
├── Materials/    Materiais do greybox e o flash branco de impacto
├── Prefabs/      Rochedo, inimigo, bala de canhão
├── Scenes/       MainMenu e Greybox_Lanes
└── Scripts/
    ├── Player/       Movimento, vida, tiro
    ├── Enemies/      Navio inimigo e spawner
    ├── Obstacles/    Rochedos e spawner
    ├── Combat/       IDamageable, projéteis
    ├── Feedback/     Hit flash, hit-stop
    ├── Camera/       Seguir, tremor, visibilidade
    ├── Level/        Fluxo da fase, pausa, dificuldade
    ├── UI/           HUD e menus
    └── Editor/       Ferramentas de build e montagem de cena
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

Para gerar o executável, use o menu **Vasco → Build → Windows**.

---

## 👥 Equipe

<!-- TODO: preencha com os nomes e links (LinkedIn / itch / ArtStation) -->
| Função | Quem |
|---|---|
| Programação e mecânicas | _seu nome_ ([@Briell-Vittu](https://github.com/Briell-Vittu)) · _nome do 2º programador_ |
| Arte | _nomes da equipe de arte_ |
| Som | _nomes_ |

Feito em uma week jam, com entrega em 04/12/2026.
