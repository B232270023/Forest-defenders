# Лаб 12 — AI prompt, code review, unit test

**Төсөл** — Forest Defenders · Unity C#

**Сонгосон функц** — Замын муруй хэсгийн байрлуулах горимд хоёр tower-ийн footprint хооронд шаардлагатай зай үлдсэн эсэхийг шалгах.

**AI хэрэгсэл** — Codex. Хоёр prompt-ийг нэг ажлын хүрээнд дарааллаар туршсан. Доор хариунуудын гол кодыг тэмдэглэв.

## Prompt 1 — Ерөнхий

> Tower-ууд давхцахгүй байх код бич.

AI-ийн санал нь хоёр tower-ийн төвийн хооронд тогтмол зай шалгах байв.

```csharp
return Vector2.Distance(a, b) >= 0.4f;
```

## Prompt 2 — Нарийвчилсан

> Forest Defenders-ийн Unity C# кодод муруй замтай map дээр tower байрлуулах зайг шалга. Төвүүдийг placement grid-ээс world coordinate руу хөрвүүлсэн гэж үз. Tower тус бүр өөр footprint радиустай. Төвүүдийн зай нь хоёр радиус дээр scene-ийн `towerClearance` утгыг нэмсэн нийлбэртэй тэнцүү эсвэл их байвал зөвшөөр. Level 1 дээр утга 0.14, Level 2 дээр 0.4 world unit. Дөрвөлжин зай ашиглаад жижиг статик функц гарга. Тоглогчийн preview болон tower тавих үйлдэл одоо ашиглаж буй validation-аараа ижил шийдвэр гаргах ёстой.

AI-ийн санал нь радиус болон clearance-ийг параметрээр авдаг дараах тооцоолол байв.

```csharp
float minimumDistance = radius + otherRadius + clearance;
return distanceSquared >= minimumDistance * minimumDistance;
```

## Харьцуулалт ба review

![Level 2 дээр ижил байрлалыг ерөнхий болон нарийвчилсан prompt-ийн кодоор шалгасан нь](prompt-comparison.png)

| Илэрсэн асуудал | Тоглоомд үзүүлэх нөлөө | Эцсийн өөрчлөлт |
| --- | --- | --- |
| Prompt 1-ийн хариу footprint-ийн радиусыг тооцоогүй | Төвүүдийн зай 0.4 хүрсэн ч хоёр tower давхцаж болно | Хоёр радиусыг хоёуланг нь тооцсон |
| Prompt 1-ийн хариу 0.4-ийг тогтмол бичсэн | Level 1 ба Level 2-ын одоогийн өөр өөр дүрмийг ялгах боломжгүй | Байрлуулалтын manager-аас scene-ийн clearance-ийг дамжуулсан |
| Prompt 2-ийн хариу одоогийн бутархай тооны хүлцлийг орхисон | Зааг орчмын ойролцоо float утга өмнөх хувилбарт зөвшөөрөгддөг байсан ч хасагдана | Дөрвөлжин зайд үйлчилдэг одоогийн 0.00001 хүлцлийг нэрлэн хадгалсан |

Нарийвчилсан prompt нь радиус, хэмжих нэгж, scene-ийн утга, яг зааг дээрх дүрмийг шийдэж өгсөн. Review хийхдээ `TowerPlacementManager`-ийн одоогийн кодтой тулгаж, prompt-д дурдаагүй хүлцлийг сэргээсэн. Эцсийн функцийг preview болон байрлуулалт хоёул ашигладаг validation дотроос дуудна.

## Эцсийн код ба тест

- [TowerFootprintSpacing.cs](../../Assets/Scripts/TowerFootprintSpacing.cs)
- [TowerPlacementManager.cs](../../Assets/Scripts/TowerPlacementManager.cs)
- [Unit test-ийн код](../../tools/lab12/Program.cs)
- [Тестийн гаралт](test-results.txt)

Repo-ийн үндсэн хавтсаас .NET 8 SDK ашиглан ажиллуулна.

```powershell
dotnet run --project tools/lab12/ForestDefenders.Tests.csproj
```

Тест нь Unity-д ашиглагдах яг ижил эх файлыг хөрвүүлдэг. 9 тохиолдлоор ижил байрлал, зай дутуу, түвшин тус бүрийн тохиргоо, яг зааг, float хүлцэл, хоёр өөр footprint-ийн хэмжээг шалгасан. GitHub Actions мөн энэ командыг ажиллуулна. Энд зөвхөн зай тооцох функцийг тестэлсэн. Unity Editor дээрх байрлуулалтын үйлдлийг тусад нь шалгах боломжтой.
