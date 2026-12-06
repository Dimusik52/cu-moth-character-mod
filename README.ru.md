# Moth Character Mod

**Casualties: Unknown** · [English](README.md) · [Авторы спрайтов](#credits)

<img src="./Moth Character Mod/assets/motthew/Head/experimentHead.png" alt="Moth" width="120">

**Moth** — четвёртый игровой персонаж для Casualties: Unknown. Его можно выбрать в одиночной игре и в лобби Casualties: Together. У него свои спрайты тела, мимика, портрет и графика панели здоровья, включая слои травм. Выбор Moth сохраняется при продолжении забега.

## Как играется Moth

| Особенность | Как работает |
| --- | --- |
| Двойной прыжок и планирование | Нажми прыжок ещё раз в воздухе для второго толчка. Удерживай прыжок при падении, чтобы планировать. Перегруз повышает расход выносливости, а сильный перегруз отключает планирование. |
| Мокрые крылья | Двойной прыжок и планирование возвращаются, когда крылья высохнут. Moth сохнет быстрее. |
| Ночное зрение | В темноте лучше видно, а ближайшие источники света освещают больше пространства. |
| Особый рацион | Перетащи подходящую одежду, тканевый предмет или листву на кнопку **Bite**. Некоторые обычные продукты вызывают рвоту. Положение и размер кнопки настраиваются во вкладке **MothCharMod**. |
| Теплоизоляция и уязвимость | Moth медленнее остывает и нагревается, запас крови меньше, а руки и ноги сильнее страдают от падений и столкновений. |

Стартовые навыки — **STR 9 · RES 6 · INT 9**. Опыт STR и INT начисляется на 20% медленнее.

## Установка

1. Установи полную версию игры, [BepInEx 5 x64](https://github.com/BepInEx/BepInEx/releases) и [CUCoreLib](https://github.com/jimmyking9999999/CUCoreLib/releases). Версии, на которых разрабатывался мод — игра **1.0.2**, BepInEx **5.4.23.6** и CUCoreLib **1.1.0**.
2. Помести `MothCharacterMod.dll` в `BepInEx/plugins/MothCharacterMod/` внутри папки игры. Спрайты встроены в DLL.
3. Запусти игру и выбери **Moth** на экране выбора персонажа.

Для кооператива установите [Casualties: Together](https://github.com/creaturefeaturelarry/casualties-together) и одинаковые версии Moth Character Mod и CUCoreLib у всех участников. Совместимость мода разрабатывалась с Together **5.5.2**.

## Сборка из исходников

Нужны .NET SDK, локальная установка игры с зависимостями и PNG из `Moth Character Mod/assets/motthew/`. Укажи свою папку игры в `ManualBaseGamePath` в файле [vars.targets](vars.targets), затем из корня репозитория запусти:

```powershell
dotnet build .\MothCharacterMod.sln -c Release
```

Сборка сохраняет DLL в `Moth Character Mod/bin/Release/net48/` и копирует DLL в папку плагина игры.

## CREDITS

- Motthew by **beebigirl**. [Original skin](https://skin.cat-bot.de/?skinid=163)
- Motthew WoundView by **shararook_**, with lightly edited hands from default Expie. [Original WoundView](https://skin.cat-bot.de/wounds?skinid=1093)
