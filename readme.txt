ФИО: Асарматова Томирис Туголбековна
Группа: ЕПИ-2-23

Задание: 3. Приложение для конвертации пакетов

    Конвертирование пакета из PCMS2  в KRSU:   [+]
    Конвертирование пакета из KRSU   в KRSU:   [+]
    Конвертирование пакета из CATS   в KRSU:   [+]
    Конвертирование пакета из EJUDGE в KRSU:   [+]

    Конвертирование пакета из PCMS2  в PCMS2:  [+]
    Конвертирование пакета из KRSU   в PCMS2:  [+]
    Конвертирование пакета из CATS   в PCMS2:  [+]
    Конвертирование пакета из EJUDGE в PCMS2:  [+]

    Конвертирование пакета из PCMS2  в CATS:   [+]
    Конвертирование пакета из KRSU   в CATS:   [+]
    Конвертирование пакета из CATS   в CATS:   [+]
    Конвертирование пакета из EJUDGE в CATS:   [+]

    Конвертирование пакета из PCMS2  в EJUDGE: [+]
    Конвертирование пакета из KRSU   в EJUDGE: [+]
    Конвертирование пакета из CATS   в EJUDGE: [+]
    Конвертирование пакета из EJUDGE в EJUDGE: [+]

    Загрузка модулей в программу через веб-приложение:   [+]


Система: Microsoft Visual Studio, Visual Studio Code
         .NET SDK 8.0 (C#), Node.js 18 (React, TypeScript)
ОС: Windows 11
Аппаратура: Процессор AMD Ryzen AI 7 350 w/ Radeon 860M (2.00 GHz);
            оперативная память 32 ГБ

СБОРКА И ЗАПУСК

1. Открыть папку с проектом.
2. Выполнить сборку решения:

   dotnet build ConverterWeb.sln -c Release

3. Установить зависимости и собрать веб-интерфейс:

   cd web
   npm install
   npm run build
   cd ..

4. Запустить приложение:

   dotnet run --project src\ProblemConverter.Api -c Release

5. Открыть в браузере:

   http://localhost:5080

Учётные записи:

   admin / 123 — администратор;
   user / 123 — пользователь.

Готовая сборка есть в папке src\ProblemConverter.Api\bin_ready, запускается через ProblemConverter.Api.exe