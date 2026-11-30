# Лаборатори 11 — Статик шинжилгээ ба dependency audit

**Төсөл:** Forest Defenders · Unity 6000.5.6f1 · C#

**Суурь commit:** `4e50c30` · **Шалгасан огноо:** 2026-11-30

## 1. Кодны чанар

Roslyn-оор `Assets/Scripts` доторх **32 C# файл**-ыг Unity Editor нөхцөлтэй болон нөхцөлгүй уншуулсан. Синтаксийн алдаа болон төслийн гурван хэв маягийн дүрмийг шалгав. Энэ шинжилгээ Unity-ийн assembly-уудыг холбож хөрвүүлэхгүй.

| Дүрэм | Тайлбар | Өмнө | Дараа |
| --- | --- | ---: | ---: |
| FD001 | Мөрийн төгсгөлд илүү зай | 7 | 0 |
| FD002 | Дараалсан илүү хоосон мөр | 5 | 0 |
| FD003 | Файлын төгсгөлд шинэ мөр дутуу | 13 | 0 |
| Roslyn | Синтаксийн алдаа | 0 | 0 |
| **Нийт** | | **25** | **0** |

[Өмнөх lint гаралт](lint-before.txt) · [Дараах lint гаралт](lint-after.txt)

Тухайлбал `DebugDisplay.cs` дээрх илүү зай, `TowerPlacementManager.cs` дээрх давхар хоосон мөр, `Enemy.cs` болон `LevelSelectionController.cs`-ийн төгсгөлийн шинэ мөрийг зассан. `.editorconfig`-д засварлагчийн үндсэн дүрмийг нэмсэн. Node.js аудитын скриптийг ESLint-аар давхар шалгав.

## 2. Хамааралтай багцын шалгалт

Unity-ийн `manifest.json` болон `packages-lock.json` файлыг харьцуулж, шууд болон дам багц, суулгах эх үүсвэр, тодорхой Unity advisory-г шалгасан. Өмнө нь 54 шууд, 69 lockfile бүртгэл байсан. Дараа нь **53 шууд, 68 lockfile бүртгэл** үлдэж, хэрэгжүүлсэн дүрмээр **0 зөрчил** гарсан. Энэ нь Unity-ийн бүх багцын эмзэг байдлын бүрэн мэдээллийн сангийн шалгалт биш.

| Ангилал | Олдвор | Авсан арга хэмжээ |
| --- | --- | --- |
| Critical, CVSS 9.2 | Unity-ийн Brotli advisory, CVE-2026-111497. Advisory-д туршилтын AI Assistant багцыг дурдсан. | `com.unity.ai.assistant` 2.17.0-pre.1-ийг manifest болон lockfile-аас хассан. Түүн рүү заасан өөр package dependency болон тоглоомын scene, prefab, animation, asset reference илрээгүй. Багцын өөрчлөлтийн дараа Unity Editor-оор дахин build хийгээгүй. |
| Нэмэлт Editor үнэлгээ шаардлагатай | Дээрх Brotli advisory болон eMudhra certificate advisory (CVE-2026-111943) нь Editor болон Package Manager-д тусдаа хамаарна. | Төслийн 6000.5.6f1 хувилбар Unity-ийн нийтэлсэн засвартай хувилбаруудын жагсаалтад байхгүй. Lab branch дээр Editor шилжүүлээгүй. Дараагийн алхам нь тусдаа branch дээр Unity-ийн заасан засвартай 6000.6.8f1 эсвэл түүнээс шинэ дэмжигдсэн хувилбараар төсөл нээж, импорт болон Windows build шалгах. |
| Medium, тохиргооны зөрчил | Manifest нь URP 17.6.0 хүссэн ч lockfile болон суусан Unity Editor бодитоор 17.5.0 ашиглаж байсан. | Manifest-ийг одоо ашиглагдаж буй 17.5.0-той тааруулсан. Энэ нь CVE биш. |
| Medium, npm | `minimatch`-ийн GHSA-g3hv-75wg-m249 advisory. npm аудит `minimatch` болон түүнийг ашигладаг ESLint-ийг хоёр бүртгэл болгон харуулсан. | ESLint 10.3.0 → 10.16.0. Шинэ lockfile-д `minimatch` 11.0.9 суусан. Дахин шалгахад 0 бүртгэл гарсан. |

[Unity inventory — өмнө](unity-inventory-before.json) · [Unity inventory — дараа](unity-inventory-after.json)

### npm audit

Энэ тайлан нь `tools/lab11/package-lock.json` дахь **аудитын хэрэгслийн** npm dependency-д хамаарна. Unity Package Manager-ийн багцуудын үнэлгээг дээр тусад нь хийсэн.

| Ангилал | Өмнө | Дараа |
| --- | ---: | ---: |
| Critical | 0 | 0 |
| High | 0 | 0 |
| Medium (npm: moderate) | 2 | 0 |
| Low | 0 | 0 |

[npm audit — өмнө](npm-audit-before.json) · [npm audit — дараа](npm-audit.json)

## 3. GitHub Actions болон давтаж ажиллуулах

GitHub Actions нь push, pull request болон гараар ажиллуулах үед C# lint, ESLint, Unity lockfile шалгалт, npm audit ажиллуулна. C# lint зөрчилтэй, Unity inventory дүрэм зөрчсөн эсвэл npm audit High/Critical илрүүлсэн үед ажил амжилтгүй болно. Тайлангууд `lab11-reports` artifact-д хадгалагдана.

[CI workflow](../../.github/workflows/lab11.yml)

Repo-ийн үндсэн хавтаснаас .NET 8 SDK болон Node.js 24 ашиглан:

```powershell
dotnet run --project tools/lab11/ForestDefenders.Lint.csproj -- Assets/Scripts
npm ci --prefix tools/lab11 --ignore-scripts --no-audit --no-fund
npm run lint --prefix tools/lab11
node tools/lab11/unity-inventory.mjs
npm audit --prefix tools/lab11 --audit-level=high --json
```

## Эх сурвалж

- [Unity — Brotli Decoder Vulnerability](https://unity.com/security/unity-brotli-decoder-vulnerability)
- [Unity — eMudhra CA Compromise](https://unity.com/security/unity-emudhra-compromise)
- [GitHub Advisory — GHSA-g3hv-75wg-m249](https://github.com/advisories/GHSA-g3hv-75wg-m249)
- [npm audit — албан ёсны заавар](https://docs.npmjs.com/cli/audit/)
