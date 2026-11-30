# Лаб 8 — Docker-оор веб апп ажиллуулах

Лабын зааварт зөвшөөрсөн жишиг аппын хувилбараар Forest Defenders нэртэй жижиг Node.js статус үйлчилгээ бэлдсэн. Нүүр хуудас `/`, ажиллагаа шалгах JSON хаяг `/health` дээр байна. Энэ аппыг Лаб 13-д хэмжилт нэмэх суурь болгож ашиглаж болно.

## Image бүтээж контейнер ажиллуулах

Docker Desktop ажиллаж байхад repo-ийн үндсэн хавтаснаас дараахыг ажиллуулна.

```powershell
cd labs/lab8
docker build --progress=plain -t forest-defenders-lab8:1.0 .
docker run -d --name lab8-smoke -p 127.0.0.1:3000:3000 forest-defenders-lab8:1.0
docker logs lab8-smoke
```

Браузераар [localhost:3000](http://localhost:3000) хаягийг нээнэ. `/health` нь HTTP 200 болон `{"status":"ok"}` буцаана. Compose-оор ажиллуулах бол эхний контейнерээ зогсоож портыг чөлөөлнө.

```powershell
docker rm -f lab8-smoke
docker compose up --build -d
docker compose logs app
docker compose down
```

## Layer caching

[Dockerfile](../../labs/lab8/Dockerfile) эхлээд `package.json` болон lockfile-ийг хуулж `npm ci` ажиллуулдаг. Дараа нь аппын эх файлуудыг хуулна. `server.mjs`-д тайлбар мөр нэмээд ахин `docker build --progress=plain -t forest-defenders-lab8:1.0 .` ажиллуулахад `npm ci` давхарга `CACHED` болж, эх код хуулах давхарга дахин хийгдэнэ. Туршилтын тайлбар мөрийг хадгалах шаардлагагүй.

## Нотолгоо

[GitHub Actions](https://github.com/B232270023/Forest-defenders/actions/workflows/lab8.yml) нь Ubuntu runner дээр Docker image бүтээж, контейнер болон Compose хувилбарыг шалгана. Амжилттай run-ийн **Artifacts → lab8-evidence** дотор:

- `running-app.png` — контейнероос үйлчилж буй аппыг Chrome-оор нээсэн зураг
- `build-output.png` — хоёр дахь Docker build-ийн бодит терминал гаралтыг харуулсан зураг
- `first-build.log`, `second-build.log`, `container.log`, `health.json` — анхны хэмжилт, гаралтууд
