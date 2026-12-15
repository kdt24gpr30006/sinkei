# Tasks: ギミック(連鎖ボーナス・CPUの忘却・特別ペア)

**Input**: [spec.md](spec.md)
**方針**: 001と同じ。1回の作業は1つのTaskだけ。各Taskは「失敗テスト → 最小実装 → 全テスト再実行」。テストは EditMode、unity-cli で実行し、テスト名・件数・合否を記録する。

## Phase 1: ロジック(TDD)

- [x] **T-19** [FR-017, FR-019 / AS-18〜AS-21 / UT-10] 失敗テスト(`ChainTests.cs`): 有効時は2組目×2・3組目以降×3(上限3)、外れて手番交代後は×1、`Start`/`Restart`で連鎖0。無効時は既存の点数どおり(合計550)。最小実装: `RuleSet.ChainBonus` と `MemoryGame` の連鎖回数。
- [x] **T-20** [FR-021 / AS-22〜AS-25 / UT-11] 失敗テスト(`CpuDecayTests.cs`): 確率1で全記憶が消える、確率0で減らない、大量試行で比率が20%付近、忘却後は覚えていないカードから選ぶ。無効時(忘却を呼ばない)は001どおり。最小実装: `CpuBrain.Decay(chance)`。
- [x] **T-21** [FR-020 / AS-26〜AS-29 / UT-12] 失敗テスト(`SpecialPairTests.cs`): シードからちょうど1組が特別ペア(再現)、成立で2倍、そのカードを含む外れで相手に10点、それ以外の外れは得点不変、無効時は001どおり。連鎖と同時有効時は倍率を掛け合わせない(max)。最小実装: `RuleSet.SpecialPair` と `MemoryGame` の特別ペア判定・罰点。
- [x] **T-22** [SC-004] 回帰: ギミックをすべて無効にした状態で既存テスト57件が合格すること(既存テストの修正・除外はしない)。

## Phase 2: Viewへの配線(部分)

- [x] **T-23** [FR-018, FR-022] タイトル画面でのギミック有効化(オプション)、HUDの連鎖倍率・特別ペア表示、罰点の表示。`MemoryGameController` の公開フィールドでCLIから取得できる名前にする。コンパイルエラー0、全テスト合格、シーン保存。
  - 完了(2026-12-15): `chainBonus`/`cpuDecay`/`specialPair`/`forgetChance` 公開フィールド、タイトル画面 ToggleChain/ToggleForget/ToggleSpecial(Awake 内コード生成、ラベル ON/OFF)、特別カード `*` 标记(表向きのみ)、保留中の罰点警告 `Special penalty +10 -> ...`、HUD `Chain xN`。74テスト合格、Play 中クリックで実証(verification.md 追加検証)。シーンファイル変更なし(UIはコード生成)。
- [x] **T-24** 演出(任意): 成立時の数字ポップ、外れ1秒間の緊張表示、CPU手番の「考える」間。根拠画像は `specs/002-memory-match-gimmicks/evidence/` に保存。
  - 実装: `MemoryGame.LastMatchPoints`(unit test 追加, 75 tests pass) + View `ScorePop`(+N 中点表示・1.2s fade)、TurnText "Not matched - shown for 1s" / "thinking..."。
  - 検証: PlayMode tests(`Assets/Tests/PlayMode/PresentationPlayTests.cs` + `MemoryMatch.PlayModeTests.asmdef`)3 tests, 0 failed(`play13.xml`)。詳細は verification.md「追加検証 2026-12-15(T-24 演出)」。

## Phase 3: 実証

- [x] **T-25** [AS-18〜AS-29] Playで決定的な確率(0.0・1.0)を使い、unity-cli のクリックと状態取得で順に実証する。操作・期待・実際・根拠・判定を `verification.md` に記録し、確認済み・未成立・未確認を分ける。push する。
  - 完了(2026-12-15): AS-18〜AS-20・AS-26〜AS-29・FR-018・FR-022 すべて Play 中 click + `get_component_values` / eval 読取で実証(verification.md 追加検証 2026-12-15)。AS-21 の R  Restart 等キーボード操作は headless Play で virtual keyboard が InputSystem に届ないため unit test のみ(正直な記録として区分記載)。
