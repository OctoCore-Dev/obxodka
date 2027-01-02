# Журнал сетевых блокировок и ТСПУ (RU Blocking Digest)

Автоматический мониторинг сетевых аномалий, блокировок РКН/ТСПУ и рекомендаций для протокола Obxodka.

---

## [24.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (23–24.12.2026): сбои мобильного интернета и «белые списки» в регионах, онлайн-мониторинг VPN РКН, поведенческий DPI и падение скорости реакции ТСПУ до минут, аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (23–24 декабря 2026)
- **Ограничения мобильного интернета и режим «белых списков» (23–24 декабря 2026)**:
  - 23–24 декабря в Москве и Московской области, Санкт-Петербурге, Новосибирской, Самарской, Волгоградской, Иркутской, Псковской, Тюменской областях, Удмуртии, Краснодарском и Приморском краях, Красноярском крае и других субъектах РФ фиксируются массовые перебои и ограничения мобильной передачи данных (МТС, «МегаФон», «Билайн», T2, Yota). При активном значке LTE/4G пользователи сталкиваются с потерей доступа к внешним ресурсам, падением скорости и сбоями мессенджеров.
  - В рамках мер безопасности (противодействие угрозам БПЛА и антитеррористические мероприятия) мобильный трафик переводится в режим **«белых списков» Минцифры** (~900 проверенных ресурсов с инфраструктурой в РФ: «Госуслуги», основные банки, сервисы «Яндекса», маркетплейсы Ozon/Wildberries, российские соцсети и мессенджеры). При этом пользователи и эксперты отмечают нестабильность и «рандомность» наполнения и работы списков у разных операторов.
- **Регуляторные действия РКН и Минцифры (23–24 декабря 2026)**:
  - РКН представил проект порядка автоматизированного онлайн-мониторинга без предварительного взаимодействия с владельцами сайтов: под постоянный контроль планируется перевести **VPN-сервисы (средства обхода блокировок)**, хостинг-провайдеров и сайты с рекомендательными технологиями.
  - Продолжается обсуждение инициативы Минцифры об обязательной маршрутизации зарубежного трафика через ТСПУ и возможном лимите **50 ГБ/мес** на международный мобильный трафик с доплатой сверх лимита.
  - Отмечаются цикличные технические аномалии при перенастройке правил ТСПУ по IP и SNI (в частности, регулярные 2-часовые кратковременные обрывы доступа к «Википедии» и Wikidata с середины декабря).
- **TLS SNI / ClientHello, поведенческий DPI, Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr)**:
  - **Поведенческий анализ и скорость реакции ТСПУ**: ТСПУ всё активнее применяют поведенческий анализ уже установленных туннелей (`JA3`/`JA4`, ритм пакетов, размеры полезной нагрузки, наличие padding-байтов до `1400–1500` байт). Соединения (включая `VLESS + REALITY`) могут формально устанавливаться, но затем «замораживаются»/блокируются по косвенным признакам. По данным исследований администраторов на Хабре, время реакции ТСПУ на новые узлы и подсети хостингов сократилось до считанных минут.
  - **Cloudflare ECH**: соединения с внешним SNI `cloudflare-ech.com` и расширением ECH по-прежнему жёстко блокируются ТСПУ методом dropping/blackholing (зависание `ClientHello` по таймауту).
  - **Порты `443` и `8443`**: оба порта контролируются поведенческим DPI; при отличии характеристик трафика от стандартного TLS на нестандартных портах (включая `8443`) ТСПУ нередко применяют превентивные ограничения.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: классический UDP-handshake имеет выраженный цифровой отпечаток и блокируется ТСПУ одним из первых; устойчивость сохраняют обфусцированные модификации (например, *AmneziaWG*) или инкапсуляция поверх веб-транспортов.
  - **Shadowsocks**: классические реализации детектируются ТСПУ; требуются более сложные связки и веб-маскировка (`WS`/`XHTTP`) с контролем поведенческих паттернов.
- **YouTube, Discord, Roblox, Steam, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck, 23–24 декабря 2026)**:
  - **YouTube и Discord**: сохраняются жёсткие ограничения — деградация/блокировка YouTube (включая исключение части доменов из национальной DNS) и официальная блокировка Discord с нестабильной работой обходных схем.
  - **Steam и Roblox**: фиксируются локальные сбои — веб-ресурсы и магазины могут открываться, однако подключение к игровым серверам периодически обрывается с ошибками «отсутствует интернет-соединение».
  - **Apple и Google**: после сбоев начала недели отмечается частичное восстановление работы сервисов в ряде регионов, но сохраняется давление РКН (удаление VPN-клиентов из российских сегментов App Store и Google Play) и периодические перебои из-за фильтрации IP-подсетей, публичных DNS (Google/Cloudflare) и TLS-сигнатур.
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - При многослойном туннелировании и DPI-обходе пакеты фрагментируются и соединения «сыпятся»/зависают; при этом ТСПУ отслеживают аномальные размеры пакетов, padding и нестандартный splitting. Безопасным базовым ориентиром для мобильных сетей и ШПД остаётся **`1280` байт**.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs` (проверено поиском по всему `src/`). В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) кандидаты для `WS`/`XHTTP` формируются динамически из доменов зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), без публичного пула SNI и без ECH.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать статический публичный `AllowedSniPool` (`cloudflare-ech.com`, `*.apple.com`, `google.com`, `discord.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и собственные ротируемые домены зеркал вне `.ru`/`.рф`/`.su`.
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): содержит `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но не имеет российского DoH-резерва (например, `https://common.dot.dns.yandex.net/dns-query`) на случай фильтрации зарубежных DNS и мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на зарубежные CDN/GitHub (`cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`).
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой `ObxodkaStream` запускает `ScheduleSmartMtuScan(4000)` с задержкой 4 секунды.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Детектор поведенческой «тихой заморозки» (~16 КБ / post-handshake drop)**: при успешном TLS-handshake и последующем зависании входящего потока без `RST`/`FIN` выполнять ускоренный failover между транспортами (`WS`/`XHTTP`/каскад) без ожидания длинного сокетного таймаута.
2. **Контроль ритма пакетов и padding**: избегать предсказуемого padding до `1400–1500` байт и характерных для туннелей пачек пакетов на старте сессии, чтобы не срабатывал поведенческий анализ ТСПУ.
3. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при блокировке зарубежных DNS и в режиме «белых списков».
4. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: добавить резервный URL `servers.json` на собственном домене вне `jsdelivr.net` и `raw.githubusercontent.com`.
5. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) для снижения потерь фрагментированных пакетов в начале сессии.

---

## [23.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (22–23.12.2026): сбои 4G и «белые списки» в регионах, планы РКН по мониторингу VPN/хостингов, наложение сбоев Xbox Live/Discord на ТСПУ, ECH/16 КБ/WireGuard/MTU и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (22–23 декабря 2026)
- **Ограничения мобильного интернета и режим «белых списков» (22–23 декабря 2026)**:
  - 22–23 декабря в Москве, Санкт-Петербурге, Новосибирской, Псковской, Свердловской, Самарской, Челябинской областях и других регионах РФ зафиксированы массовые сбои и ограничения мобильной передачи данных (МТС, «МегаФон», «Билайн», T2). При формально активном значке 4G пользователи теряли доступ к зарубежным сервисам, мессенджерам и игровым платформам.
  - Как и в предыдущие дни, ограничения применяются через ТСПУ в рамках мер безопасности (угрозы БПЛА) и учений по «устойчивости Рунета»: мобильная сеть переводится в режим **«белых списков» Минцифры** (доступны «Госуслуги», российские банки, маркетплейсы и локальные сервисы в РФ), тогда как внешний трафик и VPN блокируются. Проводной ШПД в большинстве случаев работает штатно с базовой фильтрацией ТСПУ.
- **Регуляторные действия РКН и Минцифры (22–23 декабря 2026)**:
  - 22–23 декабря стало известно о планах РКН существенно расширить перечень объектов постоянного онлайн-мониторинга: под постоянный контроль ведомства планируется перевести **VPN-сервисы (средства обхода блокировок)**, хостинг-провайдеров и сайты с рекомендательными технологиями (со снятием минимального порога аудитории).
  - Продолжается обсуждение законопроекта Минцифры об обязательной маршрутизации всего зарубежного трафика через ТСПУ и возможном лимите 50 ГБ/мес на международный мобильный трафик; 22 декабря Госдума одобрила во 2-м и 3-м чтениях очередной закон о внесудебных блокировках (ресурсы о закиси азота).
  - По данным Mediascope (опубликованы 22–23 декабря), на фоне ограничений и сложностей с обходом блокировок суточная аудитория Telegram в РФ за год сократилась примерно вдвое.
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr)**:
  - **TLS SNI / ClientHello и поведенческий DPI**: ТСПУ продолжают инспектировать открытый SNI и расширения `ClientHello` в связке с поведенческим анализом (`JA3`/`JA4`, ритм пакетов, энтропия). При срабатывании эвристики применяется `TCP RST` либо **тихий packet drop («заморозка» на пороге ~16 КБ)** без явного разрыва соединения.
  - **Cloudflare ECH**: `Encrypted ClientHello` по-прежнему жёстко блокируется ТСПУ (РКН относит ECH к инструментам обхода блокировок и ранее внёс Cloudflare в реестр ОРИ); соединения с ECH зависают по таймауту или сбрасываются.
  - **Порты `443` и `8443`**: оба порта контролируются поведенческим DPI и сканерами хостингов одинаково — простая смена `443` на `8443` без маскировки поведения трафика не защищает.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: классический UDP-handshake (`148` / `92` байта) стабильно блокируется ТСПУ у большинства мобильных и ШПД-операторов; работают только обфусцированные модификации (например, *AmneziaWG*) или инкапсуляция поверх веб-транспортов.
  - **Shadowsocks**: классические реализации детектируются эвристикой, активным пробингом и обрываются на ~16 КБ; требуются обёртки с веб-маскировкой (`WS`/`XHTTP`/`REALITY`).
- **YouTube, Discord, Roblox, Steam, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck, 22–23 декабря 2026)**:
  - **Steam и Roblox (22 декабря)**: всплеск жалоб в РФ совпал с крупным глобальным сбоем авторизации **Xbox Live** (Microsoft); при отсутствии глобальных падений у самих Valve и Roblox доступ из России дополнительно осложнялся локальной фильтрацией и маршрутизацией ТСПУ.
  - **Discord (23 декабря)**: остаётся официально заблокированным в РФ через ТСПУ; 23 декабря поверх обходных схем наложился также глобальный сбой самого Discord (США/Европа, проблемы с отправкой сообщений и голосовыми каналами).
  - **YouTube и Google**: сохраняется жёсткое замедление YouTube через ТСПУ (блокировка QUIC/HTTP/3, деградация `googlevideo.com`); в декабре также фиксируются массовые DNS-аномалии — возврат ложных ответов `NXDOMAIN` при запросах из сетей РФ к публичным зарубежным DNS (включая Google DNS `8.8.8.8`).
  - **Apple**: тотальных блокировок нет, сохраняется регуляторное давление и периодическое удаление VPN-приложений из российского App Store.
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - При туннелировании поверх `MTU 1500` на мобильных сетях и под активным DPI возрастают потери из-за фрагментации и отбрасывания крупных пакетов; безопасным базовым ориентиром остаётся **`1280` байт**.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs` (проверено поиском по всему `src/`). В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) кандидаты для `WS`/`XHTTP` формируются динамически на основе доменов зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), без статического публичного пула SNI и без ECH.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать статический публичный `AllowedSniPool` (`cloudflare-ech.com`, `*.apple.com`, `google.com`, `discord.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и собственные ротируемые домены зеркал вне `.ru`/`.рф`/`.su`.
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): содержит `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но по-прежнему не имеет российского DoH-резерва (например, `https://common.dot.dns.yandex.net/dns-query`), что критично на фоне декабрьских аномалий `NXDOMAIN` на `8.8.8.8` и режима мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` по-прежнему завязан только на зарубежные CDN/GitHub (`cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`).
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой `ObxodkaStream` запускает `ScheduleSmartMtuScan(4000)` с задержкой 4 секунды.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Быстрый детектор «тихой заморозки» (~16 КБ без `RST`/`FIN`)**: при успешном TLS-handshake на прямом `ObxodkaStream` и зависании входящего потока после первых ~14–24 КБ выполнять ускоренный failover на `WS`/`XHTTP` или каскадный узел без ожидания длинного сокетного таймаута.
2. **Российский DoH-резерв и защита от `NXDOMAIN`-спуфинга в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` и при получении `NXDOMAIN` от одного резолвера немедленно перепроверять через альтернативный DoH.
3. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: добавить резервный URL `servers.json` на собственном домене вне `jsdelivr.net` и `raw.githubusercontent.com` (и вне `.ru`/`.рф`/`.su`).
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) для снижения потерь фрагментированных пакетов в начале сессии.
5. **Контроль `ClientHello` (TLS 1.3 / `X25519`)**: не форсировать нестандартные/постквантовые расширения и ECH на мобильных сетях во избежание мгновенного сброса или заморозки на ТСПУ.

---

## [22.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (21–22.12.2026): сбои мобильной связи и «белые списки» (вкл. СПб на фоне саммита СНГ/ЕАЭС), законопроект Минцифры о ТСПУ и лимите 50 ГБ, «заморозка на 16 КБ» / ECH / WireGuard / MTU и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (21–22 декабря 2026)
- **Ограничения мобильного интернета и режим «белых списков» (21–22 декабря 2026)**:
  - 21–22 декабря в десятках регионов РФ (Москва, Санкт-Петербург, Новосибирская, Псковская, Тюменская, Иркутская области, южные и центральные регионы, Поволжье и др.) зафиксированы масштабные сбои и ограничения мобильного интернета в рамках мер безопасности при угрозах БПЛА. В Санкт-Петербурге ограничения мобильной связи и жалобы на провайдеров совпали с проведением неформального саммита лидеров стран СНГ и заседания Высшего Евразийского экономического совета.
  - При активации ограничений через ТСПУ мобильная сеть переводится в режим **«белых списков»** (стабильный доступ к госсервисам, «Госуслугам», основным маркетплейсам, банкам, российским соцсетям и мессенджерам вроде MAX), тогда как зарубежные ресурсы и VPN-туннели блокируются или работают с серьёзными сбоями.
- **Регуляторная повестка Минцифры и РКН (декабрь 2026)**:
  - Продолжается обсуждение законопроекта Минцифры о новых лицензионных требованиях к операторам связи: обязательной маршрутизации всего трафика к зарубежным доменам через ТСПУ, согласовании расширения трансграничных каналов связи и возможном лимите на зарубежный мобильный трафик (обсуждается порог **50 ГБ/мес** с доплатой сверх лимита).
  - Продолжается давление РКН на зарубежные сервисы и мессенджеры (включая ограничения в отношении WhatsApp).
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr)**:
  - **TLS SNI / ClientHello и поведенческий DPI**: ТСПУ сочетают инспекцию открытого SNI в `ClientHello` и криптографических расширений (включая `X25519MLKEM768`) с поведенческим анализом (`JA3`/`JA4`, `uTLS`, L3/L4-параметры: TTL, окно, TCP-опции). При детекции аномалий применяется сброс или **«заморозка» соединения на пороге ~16–20 КБ** без `RST`/`FIN`. Под регулярную фильтрацию попадают подсети популярных зарубежных хостингов (`Cloudflare`, `Hetzner`, `OVH`, `DigitalOcean` и др.).
  - **Cloudflare ECH**: соединения с `Encrypted ClientHello` и домены вроде `cloudflare-ech.com` блокируются ТСПУ (зависание по таймауту / сброс).
  - **Порты `443` и `8443`**: оба порта контролируются поведенческим DPI одинаково — простая смена `443` на `8443` без маскировки поведения защиты не даёт.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: классический UDP-handshake детектируется по сигнатурам и блокируется ТСПУ у большинства операторов; устойчивость сохраняют обфусцированные модификации (например, *AmneziaWG* с junk-пакетами) или инкапсуляция поверх веб-транспортов.
  - **Shadowsocks**: классические реализации детектируются эвристикой и поведенческим DPI; предпочтительны транспорты с веб-маскировкой (`WS`/`XHTTP`).
- **YouTube, Discord, Roblox, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - **YouTube и Discord**: сохраняются техническое замедление YouTube (включая фильтрацию трафика к `googlevideo.com`) и блокировка Discord на территории РФ.
  - **Roblox**: фиксируются периодические локальные сбои и точечные ограничения (голосовой чат, магазин, подключение к серверам).
  - **Apple и Google**: тотальных федеральных блокировок нет, но часть IP/доменов Google периодически попадает под фильтрацию, а в отношении Apple сохраняется регуляторное давление (удаление VPN-приложений из App Store).
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - ТСПУ выявляют искусственную фрагментацию, аномалии MSS/MTU и размеры первых пакетов; на мобильных сетях и при туннелировании поверх `MTU 1500` возрастают потери и срабатывания DPI. Безопасным ориентиром для мобильных сетей и ШПД остаётся **`1280` байт**.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) кандидаты для `WS`/`XHTTP` формируются на основе доменов зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), без статического публичного пула SNI и без ECH.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать статический публичный `AllowedSniPool` (`cloudflare-ech.com`, `*.apple.com`, `google.com`, `discord.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и собственные ротируемые домены зеркал вне `.ru`/`.рф`/`.su`.
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): содержит `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но не имеет российского DoH-резерва (например, `https://common.dot.dns.yandex.net/dns-query`) на случай блокировки зарубежных DoH и режима мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на зарубежные CDN/GitHub (`cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`).
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой `ObxodkaStream` запускает `ScheduleSmartMtuScan(4000)` с задержкой 4 секунды.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Быстрый детектор «тихой заморозки» (~16–20 КБ без `RST`/`FIN`)**: при успешном TLS-handshake на прямом `ObxodkaStream` и зависании входящего потока после первых ~14–24 КБ выполнять ускоренный failover на `WS`/`XHTTP` или каскадный узел без ожидания длинного сокетного таймаута.
2. **Контроль профиля `ClientHello` (TLS 1.3 / `X25519`)**: избегать принудительного включения постквантовых групп вроде `X25519MLKEM768` в клиентских TLS-профилях на мобильных сетях, чтобы не провоцировать сброс/заморозку на ТСПУ.
3. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при фильтрации зарубежных DoH и в режиме «белых списков».
4. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: добавить резервный URL `servers.json` на собственном домене вне `jsdelivr.net` и `raw.githubusercontent.com`.
5. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) для снижения потерь фрагментированных пакетов в начале сессии.

---

## [21.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (20–21.12.2026): сбои 4G и «белые списки» в выходные, инициативы Минцифры по ТСПУ/доменам, триггеры TLS ClientHello (`X25519MLKEM768`) и «заморозка на 16 КБ», ECH/WireGuard и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (20–21 декабря 2026)
- **Ограничения мобильного интернета и режим «белых списков» (20–21 декабря 2026)**:
  - 20–21 декабря в Москве, Санкт-Петербурге, Новосибирской, Омской, Челябинской, Ульяновской, Ростовской, Пензенской областях, Татарстане и ряде других регионов РФ зафиксированы очередные сбои и принудительные ограничения мобильной передачи данных (МТС, «МегаФон», «Билайн», T2) в рамках мер безопасности при угрозах БПЛА.
  - В период ограничений мобильный трафик переводится в режим **«белых списков» Минцифры** (~900 российских ресурсов с инфраструктурой в РФ: госсервисы, «Яндекс», маркетплейсы, банки, транспортные и городские сервисы), тогда как зарубежные ресурсы и VPN-туннели блокируются. Проводной ШПД в большинстве случаев работает штатно с базовой фильтрацией РКН/ТСПУ.
- **Регуляторный фон (декабрь 2026)**:
  - Продолжается обсуждение инициатив Минцифры и РКН: обязательной маршрутизации зарубежного трафика через ТСПУ, возможного квотирования зарубежного мобильного трафика (ориентир 50 ГБ/мес), модернизации ТСПУ/АСБИ, а также предложения об ускоренном отключении доменов в зонах `.RU`, `.РФ`, `.SU` по предписанию ведомств («правило трёх часов»).
  - По данным мониторинга («ЗаТелеком», «РосКомСвобода», GlobalCheck), обновления сигнатур и правил ТСПУ периодически вызывают побочную деградацию легитимных сервисов, корпоративного RDP и игр.
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr)**:
  - **TLS SNI / ClientHello и постквантовые расширения**: на `ntc.party` отмечается, что ТСПУ анализируют структуру `ClientHello` на лету (часто без полного TCP-reassembly) и реагируют на новые криптографические расширения — в частности, `--curves X25519MLKEM768` нередко выступает триггером сброса или зависания на мобильных сетях (в отличие от классического `X25519`).
  - **«Заморозка на 16 КБ» и поведенческий DPI**: после успешного TCP 3-way handshake и части `ClientHello` ТСПУ применяют поведенческий анализ (`JA3`/`JA4`, энтропия, размеры пакетов) и тихо замораживают соединение без `RST`/`FIN` на пороге ~16 КБ или по таймауту.
  - **Cloudflare ECH**: соединения с `Encrypted ClientHello` стабильно обрываются или блокируются ТСПУ; без принудительного отключения ECH на стороне площадок доступ из РФ нарушается.
  - **Порты `443` и `8443`**: оба порта контролируются эвристикой и поведенческим DPI одинаково — простая смена порта на `8443` без маскировки поведения защиты не даёт.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: классический UDP-handshake детектируется по сигнатурам и блокируется/шейпится ТСПУ у большинства провайдеров; устойчивость сохраняют обфусцированные модификации (например, *AmneziaWG*) или инкапсуляция поверх TCP/веб-транспортов.
  - **Shadowsocks**: классические реализации стабильно отсекаются эвристикой, активным зондингом и поведенческим DPI; предпочтительны транспорты с веб-маскировкой (`WS`/`XHTTP`).
- **YouTube, Discord, Roblox, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - **YouTube и Discord**: сохраняются действующие ограничения — искусственное замедление YouTube (включая блокировку QUIC/HTTP/3 и периодические сбои DNS) и официальная блокировка Discord.
  - **Roblox**: доступ носит волнообразный характер с периодическими ограничениями и локальными сбоями.
  - **Apple и Google**: тотальных блокировок нет, однако на фоне фильтрации зарубежных CDN и давления на магазины приложений/сервисы звонков фиксируются периодические локальные сбои.
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - Мобильные операторы (МТС, «Билайн», «МегаФон», T2) применяют более жёсткую и динамическую фильтрацию, чувствительную к размерам пакетов и фрагментации. При туннелировании поверх `MTU 1500` возрастают потери и срабатывания DPI; безопасным ориентиром для мобильных сетей и ШПД под ТСПУ остаётся **`1280` байт**.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) кандидаты для `WS`/`XHTTP` формируются на базе доменов зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), а ECH не используется.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать статический публичный `AllowedSniPool` (`cloudflare-ech.com`, `*.apple.com`, `google.com`, `discord.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и собственные ротируемые домены зеркал вне зон `.ru`/`.рф`/`.su` (с учётом обсуждаемого «правила трёх часов»).
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): содержит `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но по-прежнему не имеет российского DoH-резерва (например, `https://common.dot.dns.yandex.net/dns-query`) на случай перехвата/блокировки зарубежных DNS и мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на зарубежные CDN/GitHub (`cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`), без резерва на собственном зеркале.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на облачных edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой `ObxodkaStream` запускает `ScheduleSmartMtuScan(4000)` с задержкой 4 секунды.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Быстрый детектор «тихой заморозки» (~16 КБ без `RST`/`FIN`)**: при успешном TLS-handshake на прямом `ObxodkaStream` и зависании входящего потока после первых ~14–24 КБ выполнять ускоренный failover на `WS`/`XHTTP` или каскадный узел без ожидания длинного сокетного таймаута.
2. **Контроль профиля `ClientHello` (TLS 1.3 / `X25519`)**: избегать принудительного включения постквантовых групп вроде `X25519MLKEM768` в клиентских TLS-профилях на мобильных сетях, чтобы не провоцировать мгновенный сброс на ТСПУ.
3. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при фильтрации `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com` и в режиме «белых списков».
4. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: добавить резервный URL `servers.json` на собственном домене вне `jsdelivr.net` и `raw.githubusercontent.com` (и вне `.ru`/`.рф`/`.su`).
5. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) для снижения потерь фрагментированных пакетов в начале сессии.

---

## [20.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (18–20.12.2026): сбои 4G/«белые списки» в выходные, поправки Минцифры о ТСПУ и лимите 50 ГБ, деградация CDN/репозиториев, «заморозка на 16 КБ», ECH/WireGuard и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (18–20 декабря 2026)
- **Ограничения мобильного интернета и режим «белых списков» (19–20 декабря 2026)**:
  - В выходные дни (19–20 декабря) в Москве, Санкт-Петербурге, Новосибирской и ряде других областей РФ продолжились региональные сбои и принудительные ограничения мобильной передачи данных (4G/LTE) в рамках превентивных мер безопасности (противодействие БПЛА).
  - Мобильный трафик при этом переводится в режим **«белых списков» Минцифры** (~900 российских ресурсов: госсервисы, отечественные соцсети/мессенджеры, банки, маркетплейсы, навигация, чья инфраструктура физически размещена в РФ), тогда как зарубежные ресурсы и VPN-туннели блокируются. Проводной ШПД сохраняет штатную работу с базовой фильтрацией РКН/ТСПУ.
- **Инициатива Минцифры о пропуске зарубежного трафика через ТСПУ и лимите 50 ГБ (18–20 декабря 2026)**:
  - Продолжается обсуждение законопроекта Минцифры о новых лицензионных требованиях для операторов связи: обязательной маршрутизации всего трафика к зарубежным доменам через ТСПУ и возможном квотировании международного мобильного трафика (ориентир **50 ГБ/мес** с доплатой сверх лимита), а также модернизации ТСПУ (ML/поведенческий пост-анализ, субсидии через ГРЧЦ).
  - На фоне уплотнения фильтрации на сетях операторов отмечается сопутствующая деградация доступа и потери пакетов к зарубежным инструментам и CDN (включая точечные проблемы с `pypi.org`, GitHub и облачными CDN).
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr, GlobalCheck)**:
  - **TLS SNI / ClientHello и поведенческий DPI**: ТСПУ сочетают инспекцию открытого SNI в `ClientHello` с поведенческим анализом (`JA3`/`JA4`, энтропия, размеры и тайминги первых пакетов), применяя либо `TCP RST`, либо **тихий packet drop («заморозку»)** на ~16 КБ. Под регулярную фильтрацию попадают подсети зарубежных хостингов (`Cloudflare`, `Hetzner`, `OVH` и др.).
  - **Cloudflare ECH**: трафик с расширением `Encrypted ClientHello` стабильно блокируется ТСПУ (зависание по таймауту); РКН рекомендует российским площадкам отказ от Cloudflare в пользу отечественных CDN.
  - **Порты `443` и `8443`**: оба порта контролируются поведенческим DPI одинаково — перенос трафика с `443` на `8443` без маскировки поведения не даёт защиты.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: классический UDP-handshake распознаётся по статическим сигнатурам и блокируется ТСПУ у большинства операторов; требуются обфусцированные модификации (например, *AmneziaWG*) или обёртки.
  - **Shadowsocks**: классические реализации всё чаще отсекаются эвристикой и поведенческим DPI (сброс или заморозка после первых килобайт); более устойчивы транспорты с веб-маскировкой (`WS`/`XHTTP`).
- **YouTube, Discord, Roblox, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - **YouTube и Discord**: сохраняются действующие ограничения и точечное замедление/фильтрация на ТСПУ.
  - **Apple, Google, Roblox**: официальных тотальных блокировок устройств Apple или сервисов Google за последние 48 часов не объявлялось, однако общая политика фильтрации трансграничного трафика и CDN-сетей вызывает периодические локальные сбои.
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - Инкапсуляция туннелей поверх стандартного `MTU 1500` при активной DPI-фильтрации вызывает фрагментацию и отбрасывание пакетов; безопасный диапазон для мобильных сетей и ШПД под ТСПУ — **`1280` байт** (и ниже при двойной инкапсуляции).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) кандидаты для `WS`/`XHTTP` формируются на основе доменов зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), а ECH не применяется.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать статический публичный `AllowedSniPool` (`cloudflare-ech.com`, `*.apple.com`, `google.com`, `discord.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и ротируемые собственные домены зеркал вне зон `.ru`/`.рф`/`.su`.
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): содержит `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но по-прежнему не имеет российского DoH-резерва (например, `https://common.dot.dns.yandex.net/dns-query`) на случай фильтрации зарубежных DoH и режима мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на зарубежные CDN/GitHub (`cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`), что создаёт риск при деградации GitHub/CDN.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на облачных edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой `ObxodkaStream` запускает `ScheduleSmartMtuScan(4000)` с задержкой 4 секунды.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Быстрый детектор «тихой заморозки» (~16 КБ без `RST`/`FIN`)**: при успешном TLS-handshake на прямом `ObxodkaStream` и зависании входящего потока после первых ~14–24 КБ выполнять ускоренный failover на `WS`/`XHTTP` или каскадный узел без ожидания длинного сокетного таймаута.
2. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при блокировке `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com` и в режиме «белых списков».
3. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: добавить резервный URL `servers.json` на собственном зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) для снижения потерь фрагментированных пакетов в начале сессии.

---

## [19.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (17–19.12.2026): волна сбоев 4G/«белых списков», развитие инициативы Минцифры о ТСПУ и лимите 50 ГБ, «заморозка на 16 КБ», ECH/WireGuard и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (17–19 декабря 2026)
- **Региональные ограничения мобильного интернета и режим «белых списков» (18–19 декабря 2026)**:
  - 18–19 декабря продолжились массовые сбои и принудительное ограничение мобильной передачи данных (у **«Билайна», «МегаФона», МТС, T2 и «Ростелекома»**) в Москве, Санкт-Петербурге, Новосибирской, Иркутской, Тюменской, Псковской областях, Красноярском крае, Удмуртии и ряде других регионов РФ.
  - Основной причиной называются оперативные меры безопасности (противодействие БПЛА) с переводом мобильных сетей в режим **«белых списков»** Минцифры (доступны преимущественно госсервисы, российские маркетплейсы, банки и отечественные соцсети/видеохостинги), а также локальные перегрузки и аварии на узлах связи. Проводной ШПД сохраняет обычную фильтрацию РКН.
- **Законопроект Минцифры о пропуске зарубежного трафика через ТСПУ и субсидии ГРЧЦ (17–19 декабря 2026)**:
  - Продолжается общественная и отраслевая дискуссия вокруг инициативы Минцифры об обязательной маршрутизации всего международного трафика через ТСПУ и возможном квотировании зарубежного мобильного трафика (ориентировочно **50 ГБ/мес** с доплатой или ограничением скорости сверх лимита), а также планов по выделению ~60 млрд руб. на модернизацию аппаратной части и сигнатурных/поведенческих баз ТСПУ при ГРЧЦ.
  - Технические эксперты («ЗаТелеком», «РосКомСвобода») предупреждают о росте побочных эффектов («багов» фильтрации и перегрузки DPI): периодических сбоях доступности легитимных российских ресурсов и падении стабильности каналов.
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr, GlobalCheck)**:
  - **TLS SNI / ClientHello и поведенческий анализ**: ТСПУ продолжают эволюционировать от простого сопоставления открытого SNI и IP-списков к комплексному поведенческому/статистическому анализу (`JA3`/`JA4`, размеры и интервалы первых пакетов, ритм потока). При обнаружении признаков туннеля или запрещённого SNI применяется либо инъекция `TCP RST`, либо **тихий packet drop («заморозка»)** на ~16 КБ без `RST`/`FIN`. Под удар регулярно попадают подсети популярных зарубежных хостингов (`Cloudflare`, `OVH`, `Hetzner`, `DigitalOcean`).
  - **Cloudflare ECH**: фильтрация `Encrypted ClientHello` и внешнего SNI `cloudflare-ech.com` остаётся жёсткой — пакеты с ECH отбрасываются ТСПУ на старте или вызывают зависание сессии до таймаута/fallback.
  - **Порты `443` и `8443`**: оба порта находятся под пристальным мониторингом поведенческого DPI; простая смена `443` на `8443` не обеспечивает защиты от детекции.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: «голый» UDP-handshake распознаётся и блокируется ТСПУ у большинства провайдеров практически сразу; для работы требуются обфусцированные модификации или каскадная/веб-маскированная инкапсуляция.
  - **Shadowsocks**: классические реализации стабильно отсекаются эвристикой и поведенческими фильтрами; устойчивость сохраняют транспорты с веб-маскировкой (`WS`/`XHTTP`) и ротацией/разделением входных узлов.
- **YouTube, Discord, Roblox, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - **YouTube и Discord**: сохраняются жёсткие ограничения (инфраструктурное замедление и ограничения НСДИ для YouTube; блокировка Discord с осени 2024 года, требующая постоянной адаптации DPI-обходов).
  - **Roblox**: после снятия официальной блокировки в июне 2026 года (после внедрения механизмов *Roblox Kids* / *Roblox Select*) сервис формально разблокирован, но подвержен локальным сбоям при фильтрации зарубежных CDN и в периоды мобильных «белых списков».
  - **Apple и Google**: тотальных блокировок нет, однако из-за фильтрации зарубежных CDN и высокой нагрузки на ТСПУ сохраняются периодические региональные сбои push-уведомлений, авторизации и загрузки обновлений.
- **Падение эффективного Path MTU (`ntc.party`, Habr, GlobalCheck)**:
  - На фоне туннелирования и DPI-фильтрации отбрасывание фрагментированных пакетов и UDP-датаграмм повышенного размера остаётся частой причиной деградации скорости и обрывов. Для мобильных сетей и ШПД с ТСПУ безопасный диапазон MTU составляет **`1280–1360` байт** (`1280` для мобильных сетей).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** во всех `.cs` файлах в `src/`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для `WS`/`XHTTP` формируются кандидаты на базе доменов зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), а ECH не используется.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать статический публичный `AllowedSniPool` (`cloudflare-ech.com`, `*.apple.com`, `google.com`, `discord.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и собственные ротируемые домены зеркал вне зон `.ru`/`.рф`/`.su`, избегая одиночных неротируемых IP популярных VPS (`Hetzner`, `OVH`, `DigitalOcean`).
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): список включает `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но в нём по-прежнему отсутствует российский DoH-резерв (например, `https://common.dot.dns.yandex.net/dns-query`) на случай блокировки зарубежных DoH и режима мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` — при деградации зарубежных CDN нужен резервный URL на собственном зеркале.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на облачных edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой поток запускает `ScheduleSmartMtuScan(4000)` (задержка 4 секунды).

### 3. Конкретные действия для кодовой базы Obxodka
1. **Быстрый детектор «тихой заморозки» (~16 КБ без `RST`/`FIN`)**: при успешном TLS-handshake на прямом `ObxodkaStream` и остановке входящего потока после первых ~14–24 КБ инициировать ускоренный failover на `WS`/`XHTTP` или каскадный узел без ожидания длинного сокетного таймаута.
2. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при фильтрации `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com`.
3. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Сократить задержку MTU-скана в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: уменьшить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях), чтобы избежать потерь фрагментированных пакетов на старте сессии.

---

## [18.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (16–18.12.2026): региональные отключения 4G и «белые списки», сбой Ozon, «заморозка на 16 КБ», нестабильность Cloudflare WARP/ECH и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (16–18 декабря 2026)
- **Массовые сбои мобильного интернета и режим «белых списков» (16–18 декабря 2026)**:
  - По сообщениям СМИ и региональных сводок, 16–18 декабря в десятках регионов РФ (Москва, Санкт-Петербург, Новосибирская, Иркутская, Тюменская, Псковская, Самарская, Свердловская области, Красноярский край, Удмуртия, Хакасия и др.) зафиксированы массовые отключения, обрывы и резкое падение скорости мобильной передачи данных у **МТС, «МегаФона», «Билайна», Tele2/T2 и Yota**.
  - Ограничения объясняются превентивными мерами безопасности (угроза атак БПЛА) с использованием ТСПУ для перевода мобильного трафика в режим **«белых списков»**; проводной ШПД и Wi-Fi в большинстве случаев продолжают работать штатно с базовой фильтрацией РКН.
  - В публичном поле продолжается обсуждение декабрьской инициативы Минцифры по маршрутизации зарубежного трафика через ТСПУ и возможному лимиту международного трафика в мобильных сетях (ориентировочно **50 ГБ/мес** с доплатой сверх лимита).
- **Смежные сбои сервисов (17–18 декабря 2026)**:
  - Зафиксирован масштабный сбой маркетплейса **Ozon** (17–18 декабря, проблемы с приложениями и пунктами выдачи), а также периодические сбои банковских приложений и СБП на фоне нестабильности мобильной связи и фильтрации трафика.
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr, GlobalCheck)**:
  - **«Заморозка на 16 КБ» (~14–24 КБ)**: ТСПУ применяют каскадный анализ (сбор контекста на первых пакетах `ClientHello`, `JA3`/`JA4`, энтропия и ритм потока) и молча замораживают подозрительные туннельные сессии без `TCP RST`, в т.ч. к подсетям популярных зарубежных VPS (`Hetzner`, `OVH`, `DigitalOcean`, `Vultr`) и поверх `VLESS + REALITY`.
  - **Cloudflare ECH и WARP**: соединения с ECH и внешним SNI `cloudflare-ech.com` на узлах Cloudflare стабильно блокируются/замораживаются ТСПУ; **Cloudflare WARP** (WireGuard/MASQUE) работает крайне нестабильно на сетях большинства российских операторов.
  - **Порты `443` и `8443`**: контролируются поведенческим/ML-DPI равнозначно; перенос на `8443` защиты от детекции не даёт.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: классический UDP-handshake детектируется и блокируется автоматически; работают только обфусцированные модификации (например, *AmneziaWG*) или каскадные схемы.
  - **Shadowsocks**: классические реализации отсекаются эвристикой на старте или на пороге 16 КБ; актуальны транспорты с веб-маскировкой (`XHTTP` / `WS`) и разделение точек входа и выхода.
- **YouTube, Discord, Roblox, Apple, Google и Telegram («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - **YouTube и Discord**: сохраняются перманентные ограничения (жёсткое замедление/блокировка YouTube на ТСПУ и блокировка Discord, включая голосовые и медиа-серверы).
  - **Roblox**: доступ у большинства операторов остаётся нестабильным и подверженным локальным ограничениям, требующим VPN или DPI-фиксов.
  - **Apple, Google и Telegram**: прямых тотальных блокировок Apple/Google нет, но из-за фильтрации CDN (Cloudflare, Amazon, Google) периодически сбоят магазины приложений, пуш-уведомления и авторизация; в Telegram сохраняются перебои звонков, медиа и обновлений через CDN.
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - При работе DPI-обходов и туннелей из-за накладных расходов заголовков стандартный MTU `1500` вызывает фрагментацию и потери пакетов; для мобильных сетей и ШПД с ТСПУ рекомендуется снижение MTU (безопасный диапазон — **`1280–1360` байт**, `1280` для мобильных сетей).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для WS/XHTTP используются домены зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`, `AppConfig.MirrorDomain`), а ECH не применяется.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать публичный `AllowedSniPool` (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и ротируемые собственные домены зеркал вне зон `.ru`/`.рф`/`.su`, избегая одиночных IP популярных VPS без каскадирования/edge-ротации.
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): есть `doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`, но по-прежнему отсутствует российский DoH-резерв (например, `https://common.dot.dns.yandex.net/dns-query`) на случай блокировки зарубежных DoH и мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` — нужен резервный URL на собственном зеркале.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на edge-транспортах сразу фиксируется `SmartMtuEngine.DefaultMtu` (`1280`), а прямой `ObxodkaStream` ждёт `ScheduleSmartMtuScan(4000)` (4 секунды).

### 3. Конкретные действия для кодовой базы Obxodka
1. **Детектор «заморозки на 16 КБ» без `RST`/`FIN`**: при успешном TLS-handshake на прямом `ObxodkaStream` и тихом зависании потока после первых ~14–24 КБ оперативно переключаться на WS/XHTTP или каскадный узел без ожидания длинного таймаута сокета.
2. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при фильтрации зарубежных DoH и мобильных «белых списках».
3. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или сразу стартовать с `1280` на мобильных сетях).

---

## [15.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (13–15.12.2026): законопроект Минцифры о пропуске зарубежного трафика через ТСПУ и лимите 50 ГБ, мобильные «белые списки», «заморозка на 16 КБ», ECH/WireGuard и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (13–15 декабря 2026)
- **Законопроект Минцифры о трафике через ТСПУ и лимитах (14 декабря 2026)**:
  - По сообщениям «Коммерсанта» и «Интерфакса», Минцифры подготовило поправки к требованиям лицензирования операторов связи: весь трафик к зарубежным доменам планируется пропускать исключительно через ТСПУ, увеличение ёмкости трансграничных каналов потребует согласования с министерством, а для мобильного интернета обсуждается порог международного трафика (предварительно **50 ГБ/мес**) с отдельной тарификацией сверх лимита.
- **Массовые сбои мобильного интернета и «белые списки» (14–15 декабря 2026)**:
  - По данным «Сбой.рф» и региональных сводок, в Москве, Санкт-Петербурге, Краснодарском крае, Нижегородской, Новосибирской, Свердловской, Челябинской областях, Татарстане и ряде других регионов продолжаются перебои мобильного интернета у **МТС, «МегаФона», «Билайна» и T2** с переводом в режим **«белых списков»** (~900 российских ресурсов: госсервисы, банки, «Яндекс», VK/MAX, маркетплейсы, СМИ) на фоне мер безопасности против БПЛА. Зарубежные ресурсы и VPN-туннели при этом отсекаются; фиксированный (проводной) ШПД работает штатно с обычной фильтрацией РКН.
- **TLS SNI / ClientHello, «заморозка на 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr, GlobalCheck)**:
  - **«Заморозка на 16 КБ» (~14–25 КБ / ~25 пакетов)**: ТСПУ продолжают выявлять зарубежные TLS-сессии по ранним метаданным и подсетям популярных VPS (Hetzner, OVH, DigitalOcean, Vultr) и молча замораживать поток без `TCP RST`/`FIN` (в т.ч. поверх `VLESS + REALITY`), оставляя соединение внешне «живым».
  - **Cloudflare ECH**: соединения с ECH и `cloudflare-ech.com` стабильно блокируются/замораживаются ТСПУ, что отражается как массовое «покраснение» HTTPS-узлов Cloudflare на **GlobalCheck**.
  - **Порты `443` и `8443`**: фильтруются поведенческим/ML-DPI одинаково; перенос на `8443` не спасает от блокировок.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: «чистый» UDP-handshake блокируется практически повсеместно; даже обфусцированные модификации (например, *AmneziaWG*) периодически сталкиваются с деградацией скорости или блокировкой пулов UDP-портов из-за поведенческого анализа.
  - **Shadowsocks**: классические реализации детектируются эвристикой и ML-DPI; актуальны транспорты с веб-маскировкой (`XHTTP`/`WS`) и каскадные схемы через промежуточные узлы.
- **YouTube, Discord, Roblox, Apple, Google и Telegram («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - **YouTube и Discord**: сохраняются жёсткие ограничения (YouTube ограничивается на уровне инфраструктуры и НСДИ; Discord заблокирован и требует обхода DPI/VPN).
  - **Roblox**: фиксируются периодические/региональные ограничения и сбои, в т.ч. из-за привязки части игровых API и авторизации (`auth.roblox.com`) к инфраструктуре Cloudflare и ECH.
  - **Apple, Google и Telegram**: «ЗаТелеком» и «РосКомСвобода» отмечают периодические побочные/веерные сбои сервисов Apple/Google и зарубежных CDN на фоне модернизации и перегрузки узлов ТСПУ; в Telegram фиксируются точечные региональные сбои при общей фильтрации протоколов обхода.
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - При работе DPI-desync и VPN-туннелей стандартный MTU `1500` провоцирует фрагментацию и потери пакетов на мобильных сетях и ШПД с ТСПУ. Безопасный рабочий диапазон — **`1280–1360` байт** (`1280` для мобильных сетей).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `EncodeObfuscatedEndpoint`/`DecodeObfuscatedEndpoint` (`obx://`).
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/**/*.cs`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для WS/XHTTP используются домены зеркал (`BootstrapConfig.Mirrors`, `AppConfig.PrimaryDomain`), для прямого `ObxodkaStream` — **Zero-SNI**; ECH не применяется.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать публичный `AllowedSniPool` (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и ротируемые собственные домены зеркал вне зон `.ru`/`.рф`/`.su`.
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): есть китайские и западные DoH (`doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`), но отсутствует российский DoH-резерв (например, `https://common.dot.dns.yandex.net/dns-query`) на случай фильтрации зарубежных DoH и мобильных «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` — нужен резервный URL на собственном зеркале.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на edge-транспортах сразу фиксируется MTU `1280`, а прямой `ObxodkaStream` ждёт `ScheduleSmartMtuScan(4000)` (4 секунды).

### 3. Конкретные действия для кодовой базы Obxodka
1. **Детектор «заморозки на 16 КБ» без `RST`/`FIN`**: при успешном TLS-handshake на прямом `ObxodkaStream` и тихом зависании потока после первых ~15–25 КБ оперативно переключаться на WS/XHTTP или каскадный узел без ожидания длинного таймаута сокета.
2. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при блокировке `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com`.
3. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или сразу стартовать с `1280` на мобильных сетях).

---

## [13.12.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (11–13.12.2026): проект РКН по модернизации АСБИ при ГРЧЦ, выходные сбои 4G и «белые списки», аномалии на PyPI/Cloudflare, «эффект 16 КБ» и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (11–13 декабря 2026)
- **Модернизация системы блокировок АСБИ при ГРЧЦ (11–12 декабря 2026)**:
  - РКН вынес на общественное обсуждение проект выделения крупной субсидии ГРЧЦ на развитие АСБИ — ресурсы направляются на создание новых сигнатурных и поведенческих механизмов распознавания и подавления современного VPN-трафика без расшифровки, а также на ужесточение требований к хостинг-провайдерам.
- **Массовые сбои мобильного интернета (4G/LTE) и «белые списки» (12–13 декабря 2026)**:
  - В выходные 12–13 декабря зафиксирована очередная волна ограничений мобильной передачи данных (вплоть до деградации в 2G или перевода в режим «белых списков») у **МТС, «МегаФона», «Билайна», T2 и Yota** в Москве, Санкт-Петербурге, Нижегородской, Новосибирской, Свердловской, Ростовской областях и других регионах на фоне мер безопасности против БПЛА (подтверждённых на «Прямой линии» 10 декабря).
  - Независимые замеры с мобильных модемов подтверждают, что в режиме «белых списков» доступность даже части отечественных облачных платформ избирательна и зависит от локальных правил ТСПУ; сторонние VPN на сотовой сети не проходят, оставляя рабочим проводной Wi-Fi.
- **Побочные сбои зарубежной инфраструктуры, Cloudflare и репозиториев (`ntc.party`, Habr, OONI)**:
  - На фоне ужесточения фильтрации фиксируются таймауты и аномалии доступа к зарубежным CDN (включая **Cloudflare**), репозиториям разработки (в т.ч. перебои с **PyPI**) и отдельным информационным ресурсам (рост аномалий к англоязычной «Википедии» по данным OONI).
- **TLS SNI / ClientHello, «эффект 16 КБ», Cloudflare ECH и порты `443` / `8443` (`ntc.party`, Habr)**:
  - **«Заморозка на 16 КБ» (~15–20 КБ / ~15–25 пакетов)**: ТСПУ всё активнее выносят вердикт по ранним метаданным соединения (`ClientHello`, `JA3`/`JA4`, размеры и интервалы первых пакетов) и молча дропают поток без `RST`/`FIN` после первых ~16 КБ; под точечные блокировки и активное зондирование всё чаще попадают IP зарубежных VPS даже под `VLESS + REALITY`.
  - **Cloudflare ECH**: соединения с `cloudflare-ech.com` и расширением ECH стабильно блокируются/замораживаются ТСПУ.
  - **Порты `443` и `8443`**: фильтруются поведенческим/ML-анализом одинаково, перенос на `8443` защиты не даёт.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: «чистый» UDP-handshake блокируется практически мгновенно на уровне операторов; работают только обфусцированные модификации (например, *AmneziaWG*).
  - **Shadowsocks**: классические реализации детектируются эвристикой и ML-DPI на трансграничных узлах; актуальными остаются транспорты с веб-маскировкой (`XHTTP`/`gRPC`/каскадные мультихопы).
- **YouTube, Discord, Roblox, Apple и Google («ЗаТелеком», «РосКомСвобода», GlobalCheck)**:
  - Сохраняются жёсткое замедление YouTube и блокировка Discord; пользователи массово используют обходные решения (`zapret`, прокси, VPN). Продолжается давление на зарубежные облачные/сервисные контуры (Apple/Google/Cloudflare).
  - **GlobalCheck**, OONI и «ЗаТелеком» фиксируют региональную доступность и рост аномалий, однако базовые HTTP/IP-проверки по-прежнему не отражают тихую «заморозку на 16 КБ».
- **Падение эффективного Path MTU (`ntc.party`, Habr)**:
  - Несоответствие MTU/MSS и фрагментация на мобильных сетях (CGNAT/GTP) и ШПД с ТСПУ провоцируют обрывы после handshake и триггерят поведенческие эвристики; при этом простая клиентская фрагментация теряет эффективность из-за роста глубины буферизации ТСПУ. Безопасный диапазон — **`1280–1360` байт** (`1280` для мобильных сетей).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Путь `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по этому пути **отсутствует**. Актуальный класс находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) (`namespace obxodka.Config`) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы `obx://`.
- **Поле `AllowedSniPool`**: полностью **отсутствует** в `src/` (проверено поиском по всему `src/**/*.cs`). В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для WS/XHTTP используются домены зеркал из `BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`, для прямого `ObxodkaStream` — **Zero-SNI**; ECH не применяется.
- **Рекомендуемые замены и смежные зоны риска**:
  - **SNI и зеркала**: не возвращать публичный `AllowedSniPool` (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять Zero-SNI на прямом `ObxodkaStream` и ротируемые собственные домены зеркал вне зон `.ru`/`.рф`/`.su` (а также снижать зависимость от одиночных IP зарубежных VPS без edge-ротации).
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): есть китайские и западные DoH (`doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`), но по-прежнему отсутствует российский DoH-резерв (например, `https://common.dot.dns.yandex.net/dns-query`) на случай блокировки зарубежного DoH и «белых списков».
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` — нужен независимый fallback-URL на собственном зеркале.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L15-L22): на edge-транспортах (`ObxodkaWebSocketTransport`, `ObxodkaXhttpTransport`, `ObxodkaRealityTransport`) MTU сразу фиксируется в `1280`, а прямой `ObxodkaStream` ждёт `ScheduleSmartMtuScan(4000)` (4 секунды).

### 3. Конкретные действия для кодовой базы Obxodka
1. **Детектор «заморозки на 16 КБ» без `RST`/`FIN`**: при успешном TLS-handshake на прямом `ObxodkaStream` и тихом зависании потока после первых ~15–20 КБ быстро переключаться на WS/XHTTP или каскадный узел, не дожидаясь длинного таймаута сокета.
2. **Российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: добавить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при фильтрации `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com`.
3. **Независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: добавить резервный URL `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: сократить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или сразу стартовать с `1280` на мобильных сетях).

---

## [07.12.2026 16:57 UTC+5] — Мониторинг за 24–48 часов (05–07.12.2026): массовые сбои мобильных сетей и «белые списки» в 25–40+ регионах, «заморозка на 16 КБ» без `RST`/`FIN`, ML-DPI на `443`/`8443` и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (5–7 декабря 2026)
- **Массовые сбои мобильного интернета и режим «белых списков» (5–7 декабря 2026)**:
  - Зафиксирована новая волна перебоев мобильной связи у **МТС, «МегаФона», «Билайна», T2 и Yota** более чем в **25–40 регионах РФ** (Москва, Санкт-Петербург, Свердловская, Новосибирская, Самарская, Ростовская, Челябинская, Нижегородская области, Краснодарский и Красноярский края, Татарстан и др.).
  - Ограничения вводятся на фоне мер безопасности против БПЛА и перенастроек ТСПУ: мобильная передача данных переводится в режим **«белых списков»** (доступны преимущественно госсервисы, банки и ключевые отечественные площадки), тогда как зарубежные ресурсы и VPN-трафик отсекаются.
- **«Заморозка на 16 КБ» (16 384 байт) без `RST`/`FIN` (`ntc.party`, Habr, *Red Atlas*)**:
  - На мобильных сетях **МТС, «Билайна» и «МегаФона»** подтверждается точечная фильтрация к подсетям **Hetzner, OVH, DigitalOcean, Vultr** и ряду CDN-узлов: TCP и TLS-handshake проходят успешно, но после передачи первых **~14–25 КБ** (характерный порог **16 384 байт**) поток молча замирает без отправки `TCP RST` или `FIN`. Обычные пинги и проверка портов продолжают показывать доступность IP.
- **Поведенческий ML-DPI и сокращение времени реакции (`ntc.party`, Habr)**:
  - ТСПУ используют первые пакеты соединения (SYN, TLS `ClientHello`, `JA3`/`JA4`, TCP-опции `MSS`/`Window Scale`/`SACK`/`Timestamps`, а также длину/padding `ClientHello`) для пассивного сбора контекста и последующей блокировки или троттлинга на рубеже 16 КБ.
  - Отмечается сокращение времени автоматического бана новых конфигураций и одиночных VPN-IP до **минут**, а также «плавающие» сбои легитимных зарубежных хостингов на фоне обновления правил против `VLESS/Reality`, `XHTTP` и прочих современных транспортов.
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443 (`ntc.party`, Habr, GlobalCheck)**:
  - **Cloudflare ECH** (`encrypted_client_hello` + внешний SNI `cloudflare-ech.com`) стабильно «замораживается» ТСПУ методом тихого дропа пакетов без `RST`, вызывая таймауты около минуты до отката. На `ntc.party` фиксируется активный подбор `--dpi-desync`-стратегий и «белых SNI» для `zapret`/`ByeDPI`.
  - **Порты 443 и 8443**: контролируются поведенческим DPI равнозначно; `8443` как альтернативный HTTPS/прокси-порт остаётся под усиленным мониторингом.
- **WireGuard и Shadowsocks (`ntc.party`, «ЗаТелеком», «РосКомСвобода»)**:
  - **WireGuard**: «чистый» протокол мгновенно детектируется и блокируется по статическим отпечаткам UDP-рукопожатия; работоспособны только обфусцированные варианты (например, *AmneziaWG*) или инкапсуляция.
  - **Shadowsocks**: классические и слабо маскированные потоки подвергаются эвристическому/ML-детектированию и троттлингу.
- **YouTube, Discord, Roblox, Apple и Google**:
  - **YouTube и Discord**: сохраняются жёсткое замедление/ограничение YouTube и официальная блокировка Discord (в РФ доступ только через обход DPI/VPN; на фоне спроса продолжают появляться вредоносные подделки «ускорителей»).
  - **Roblox**: после официальной разблокировки в июне 2026 года (с выполнением требований регулятора и отключением общего чата) работает в штатном режиме; жалобы носят локальный характер на фоне общих сбоев мобильных сетей.
  - **Apple и Google**: сохраняется блокировка **FaceTime** (введённая в конце 2025 года), а также периодическая нестабильность зарубежных CDN/облачных узлов из-за фильтрации ТСПУ.
  - *Источники*: «ЗаТелеком» и «РосКомСвобода» освещают эскалацию DPI и регуляторные меры; **GlobalCheck** показывает базовую доступность IP/доменов, но не выявляет «заморозку на 16 КБ» и региональный шейпинг.
- **Падение эффективного Path MTU (`ntc.party`, Habr, мобильные сети и ШПД)**:
  - Несоответствие MTU/MSS и фрагментация пакетов на мобильных сетях (GTP/CGNAT) и ШПД с ТСПУ провоцируют обрывы после handshake и срабатывание статистических эвристик ML-DPI; безопасный рабочий диапазон остаётся **`1280–1360` байт** (для мобильных сетей — **`1280`**).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по указанному пути **отсутствует**. Актуальный класс `AppSecrets` находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и методы кодирования/декодирования `obx://`.
- **Статус `AllowedSniPool`**: полностью отсутствует в `src/` (проверено поиском по всему дереву `src/`). В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для прямого `ObxodkaStream` используется **Zero-SNI**, а для WebSocket / XHTTP — собственные домены зеркал (`BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`). ECH не используется.
- **Уязвимые места в смежных конфигах**:
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39) (`DohResolvers`): содержит китайские и западные DoH (`doh.pub`, `dns.alidns.com`, `cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`), но не имеет ни одного российского DoH-резерва (уязвимо при вводе «белых списков» и фильтрации зарубежного DoH).
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` завязан только на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22) (`ArmTrafficWatchdog`): `ScheduleSmartMtuScan(4000)` ждёт 4 секунды на прямом `ObxodkaStream` (для edge-транспортов сразу вызывается `LockEdgeTransportMtu` с `1280`).
- **Рекомендуемые замены**:
  - Для `AllowedSniPool`: не возвращать пул публичных доменов (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять **Zero-SNI** для прямого IP и собственные ротируемые домены зеркал (вне зон `.RU`/`.РФ`) для WS/XHTTP.
  - Для `DnsDefaults.cs`: добавить российский DoH-резолвер (например, `https://common.dot.dns.yandex.net/dns-query`) как резерв при блокировке зарубежных DoH.
  - Для `MirrorConfig.cs`: добавить собственный discovery-URL вне `jsdelivr.net` и `raw.githubusercontent.com`.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Детектор «заморозки на 16 КБ» без `RST`/`FIN` и ускорение failover**: на прямом `ObxodkaStream` к VPS (Hetzner/OVH/DO/Vultr) при успешном handshake и остановке входящего потока в районе первых ~16 КБ оперативно переключаться на edge-транспорты (WS/XHTTP) без длительного ожидания таймаута.
2. **Добавить российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L39)**: включить отечественный DoH-эндпоинт в `DohResolvers` для устойчивости резолвинга при фильтрации `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com`.
3. **Добавить независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: снизить задержку `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) для исключения фрагментации первых пакетов на ТСПУ.

---

## [03.12.2026 05:47 UTC+5] — Мониторинг за 24–48 часов (01–03.12.2026): сбои мобильных сетей и «белые списки», ускорение авто-банов до минут, «заморозка на 16 КБ» и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (1–3 декабря 2026)
- **Массовые сбои мобильного интернета и режим «белых списков» (1–3 декабря 2026)**:
  - Зафиксированы очередные волны перебоев мобильной связи у **МТС, «МегаФона», «Билайна» и T2** в Москве, Санкт-Петербурге, Краснодарском крае, Свердловской, Новосибирской, Самарской, Ростовской, Челябинской областях и ряде других субъектов РФ (на фоне мер против БПЛА и перенастроек ТСПУ).
  - При вводе ограничений ТСПУ переводит мобильный трафик в режим **«белых списков»**: сохраняется доступ к «Госуслугам», сайтам органов власти, крупным банкам, маркетплейсам, РЖД, «ВКонтакте», «Одноклассникам» и мессенджеру «МАКС», тогда как зарубежные ресурсы и VPN-трафик отсекаются.
- **«Заморозка на 16 КБ» (16 384 байт) без `RST`/`FIN` (Habr, iXBT, *Red Atlas*)**:
  - На сетях **МТС** и **«Билайна»** подтверждается фильтрация по объёму к подсетям **Hetzner, OVH, DigitalOcean, Vultr, Contabo и Cloudflare**: TCP и TLS-handshake проходят успешно, но ровно после **16 384 байт** (одной полной TLS-записи) поток данных замирает без отправки `TCP RST` или `FIN`. Обычные пинги и проверка порта `443` при этом показывают доступность IP.
- **Автоматизация банов IP за минуты (2 декабря 2026, Habr)**:
  - По данным исследований серверной инфраструктуры на Хабре, связка АСБИ+ТСПУ перешла от многочасовых/суточных циклов блокировки к почти мгновенной автоматической реакции: новые IP-адреса и одиночные VPN-узлы могут уходить в бан за **считанные минуты** на основе поведенческого/ML-анализа (`JA3`/`JA4`, энтропия, распределение размеров пакетов и ритм рукопожатий).
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443 (`ntc.party`, Habr)**:
  - ТСПУ продолжают блокировать и «замораживать» соединения с **Cloudflare ECH** (`encrypted_client_hello` / `cloudflare-ech.com`) и фильтровать подсети Cloudflare; при этом простые методы фрагментации (`fragment`, `finalMask`) теряют эффективность из-за увеличения глубины буферизации DPI.
  - Порты **443** и **8443** контролируются поведенческим анализом равнозначно; на `8443` трафик дополнительно подвергается превентивной классификации.
- **WireGuard и Shadowsocks (`ntc.party`, Habr)**:
  - **WireGuard**: «чистый» протокол мгновенно детектируется по детерминированным размерам пакетов рукопожатия (`148` и `92` байта); работают только обфусцированные модификации (например, *AmneziaWG* с junk/padding) или туннелирование в маскирующие транспорты.
  - **Shadowsocks**: классические и неплагинированные потоки уверенно выявляются эвристиками и ML-DPI.
- **YouTube, Discord, Roblox, Apple и Google**:
  - **YouTube и Discord**: сохраняются жёсткое замедление/блокировка YouTube (включая отсутствие ключевых доменов в базе НСДИ) и официальная блокировка Discord; без обхода DPI/VPN сервисы не работают.
  - **Roblox**: блокировка, введённая в декабре 2025 года, остаётся в силе — стабильного доступа без средств обхода нет.
  - **Apple и Google**: тотальной блокировки экосистем нет, но сохраняется блокировка **FaceTime**, периодические сбои App Store и нестабильность вспомогательных сервисов Google на фоне деградации кэш-инфраструктуры и фильтрации зарубежного DNS/DoH.
  - *Источники*: **«ЗаТелеком»** и **GlobalCheck** фиксируют фрагментацию доступа и перегрузки ТСПУ (при этом базовые проверки IP в GlobalCheck не выявляют «заморозку на 16 КБ»); «РосКомСвобода» ранее приостановила активную операционную работу в прежнем формате.
- **Падение эффективного Path MTU (`ntc.party`, мобильные сети и ШПД)**:
  - Инкапсуляция поверх стандартного MTU `1420–1500` провоцирует фрагментацию, потерю пакетов и срабатывание эвристик DPI на ТСПУ; безопасный рабочий диапазон — **`1280–1360` байт** (для мобильных сетей — `1280`).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по указанному пути **отсутствует**. Актуальный класс расположен в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и кодирование/декодирование `obx://`.
- **Статус `AllowedSniPool`**: полностью отсутствует в `src/` (проверено поиском по всему дереву `src/`). В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для прямого `ObxodkaStream` используется **Zero-SNI** (`EffectiveSni = null`), а для WebSocket / XHTTP — собственные зеркала (`BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`). ECH не используется.
- **Актуальные уязвимые места в смежных конфигах**:
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L37) (`DohResolvers`): только зарубежные DoH (`cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`), уязвимые к фильтрации ТСПУ.
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` зависит только от `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22) (`ArmTrafficWatchdog`): `ScheduleSmartMtuScan(4000)` ждёт 4 секунды на прямом `ObxodkaStream` (для edge-транспортов сразу вызывается `LockEdgeTransportMtu` с `1280`).
- **Рекомендуемые замены**:
  - Для `AllowedSniPool`: не возвращать пул публичных доменов (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять **Zero-SNI** для прямого IP и собственные домены зеркал (вне зон `.RU`/`.РФ`) для WS/XHTTP.
  - Для `DnsDefaults.cs`: добавить российский DoH-резолвер (например, `https://common.dot.dns.yandex.net/dns-query`) как резерв при блокировке зарубежных DoH.
  - Для `MirrorConfig.cs`: добавить собственный discovery-URL вне `jsdelivr.net` и `raw.githubusercontent.com`.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Детектор «заморозки на 16 КБ» без `RST`/`FIN` и ускорение failover**: на прямом `ObxodkaStream` к VPS (Hetzner/OVH/DO/Vultr) при успешном handshake и остановке входящего потока в районе первых ~16 КБ быстро переключаться на edge-транспорты (WS/XHTTP) и не тратить ретраи на заблокированный 16-КБ-фильтром IP (с учётом того, что авто-бан IP сейчас может срабатывать за минуты).
2. **Добавить российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L37)**: включить отечественный DoH-эндпоинт в `DohResolvers` для сохранения резолвинга при блокировке `cloudflare-dns.com`, `1.1.1.1` и `8.8.8.8`.
3. **Добавить независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: снизить задержку `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) во избежание потерь и фрагментации первых пакетов на ТСПУ.

---

## [02.12.2026 04:05 UTC+5] — Мониторинг за 24–48 часов (30.11–02.12.2026): сбои мобильных сетей и «белые списки», «заморозка на 16 КБ», регламент снятия доменов `.RU`/`.РФ` за 3 часа и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (30 ноября — 2 декабря 2026)
- **Массовые сбои мобильного интернета и режим «белых списков» (30 ноября — 2 декабря 2026)**:
  - Зафиксированы массовые жалобы абонентов **МТС, «МегаФона», «Билайна» и T2 (Tele2)** в Москве, Санкт-Петербурге, Новосибирской, Самарской областях и десятках других регионов РФ (при штатной работе проводного ШПД и голосовой связи).
  - В ряде субъектов мобильная передача данных временно переводилась на фильтрацию по **«белым спискам»** (доступны преимущественно государственные, банковские и социально значимые сервисы из перечня Минцифры); также отмечались сбои приложений самих операторов из-за проблем маршрутизации на фоне фильтрации VPN.
- **«Заморозка на 16 КБ» к зарубежным хостингам и CDN (30 ноября — 2 декабря 2026, *Red Atlas*, Habr, iXBT)**:
  - На мобильной сети **МТС** (в т. ч. узлы уровня `AS30881`) подтверждается массовая потоковая заморозка к подсетям **Hetzner, OVH, DigitalOcean, Vultr, Contabo**, а также к отдельным узлам **Akamai** (за которыми работают сервисы Microsoft и Apple).
  - Механика: TCP и TLS-handshake проходят успешно, но ровно после **16 384 байт (16 КБ)** поток намертво зависает **без отправки `TCP RST` или `FIN`**. Пинги и проверка портов при этом показывают доступность IP.
- **Новый регламент контроля доменов `.RU` / `.РФ` (начало декабря 2026, Минцифры / РКН)**:
  - Вышли на финальную стадию регламенты, обязывающие регистраторов национальных доменных зон снимать домены с делегирования по требованию ведомств в течение **3 часов**, что дополняет фильтрацию на ТСПУ полным отключением домена, поддоменов и почты.
- **TLS SNI / ClientHello, Cloudflare ECH, порты 443 / 8443 и DoH (`ntc.party`, Habr)**:
  - ТСПУ продолжают тихо замораживать соединения с расширением **Cloudflare ECH** (`encrypted_client_hello` + внешний SNI `cloudflare-ech.com` к IP Cloudflare), провоцируя минутное зависание до отката.
  - Порты **443** и **8443** фильтруются равнозначно через поведенческий/ML-DPI (`JA3`/`JA4`, тайминги, размеры пакетов, асимметрия потока); срок жизни одиночных зарубежных VPS сократился до часов — нескольких дней. Фиксируется активная фильтрация зарубежных DNS/DoH (`1.1.1.1`, `8.8.8.8`).
- **WireGuard и Shadowsocks (`ntc.party`)**:
  - **WireGuard**: «чистый» протокол стабильно блокируется по статическим сигнатурам первого UDP-пакета handshake или замораживается после нескольких пакетов; работают только обфусцированные модификации (например, *AmneziaWG*).
  - **Shadowsocks**: классические и немаскированные потоки выявляются эвристиками и ML-DPI.
- **YouTube, Discord, Roblox, Apple и Google**:
  - **YouTube и Discord**: сохраняются ограничения и замедление YouTube, а также блокировка Discord; работа без обхода невозможна (на фоне чего фиксируются волны вредоносных подделок вроде фейковых *Discord Zapret*).
  - **Roblox**: в начале декабря вновь зафиксированы всплески жалоб на доступ к серверам и запуск игры; игроки массово сталкиваются с нестабильностью подключений.
  - **Apple и Google**: тотальной блокировки экосистем нет, но сохраняются локальные сбои API/CDN (в т. ч. на узлах Akamai и из-за фильтрации DoH), а также ранее введённые ограничения отдельных функций (например, FaceTime).
  - *Источники*: «ЗаТелеком» фиксирует деградацию и перегрузки на узлах ТСПУ; **GlobalCheck** отражает базовую доступность IP/доменов, но не выявляет «заморозку на 16 КБ» и региональный шейпинг; «РосКомСвобода» ранее приостановила/трансформировала активную операционную деятельность.
- **Падение эффективного Path MTU (`ntc.party`, мобильные сети и ШПД)**:
  - На мобильных сетях и ШПД с ТСПУ при превышении реального MTU фрагментированные `ClientHello` или инкапсулированные пакеты дропаются, вызывая зависание после handshake или *bufferbloat*; стабильный диапазон остаётся **`1280–1360` байт** (для проблемных мобильных трасс — `1280`).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по данному пути **отсутствует**. Актуальный класс расположен в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) и содержит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и кодирование/декодирование `obx://`.
- **Статус `AllowedSniPool`**: полностью отсутствует в `src/`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для прямого `ObxodkaStream` используется **Zero-SNI** (`EffectiveSni = null`), а для WebSocket / XHTTP — собственные зеркала (`BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`). ECH не используется.
- **Уязвимые точки в смежных конфигах**:
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L37) (`DohResolvers`): только зарубежные DoH (`cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`), уязвимые к перехвату/блокировке ТСПУ.
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19) (`RemoteServersDiscoveryUrls`): discovery `servers.json` зависит только от `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22) (`ArmTrafficWatchdog`): `ScheduleSmartMtuScan(4000)` ждёт 4 секунды на прямом `ObxodkaStream` (для edge-транспортов сразу вызывается `LockEdgeTransportMtu` с `1280`).
- **Рекомендуемые замены**:
  - Для `AllowedSniPool`: не возвращать пул публичных доменов (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять **Zero-SNI** для прямого IP и собственные домены зеркал для WS/XHTTP; с учётом риска снятия `.RU`/`.РФ` доменов за 3 часа не привязывать критичную edge-инфраструктуру к российским доменным зонам.
  - Для `DnsDefaults.cs`: добавить российский DoH-резолвер (например, `https://common.dot.dns.yandex.net/dns-query`) как резерв при блокировке зарубежных DoH.
  - Для `MirrorConfig.cs`: добавить собственный discovery-URL вне `jsdelivr.net` и `raw.githubusercontent.com`.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Быстрый детектор «заморозки на 16 КБ» без `RST`/`FIN`**: на прямом `ObxodkaStream` к VPS (Hetzner/OVH/DO/Vultr) при успешном handshake и остановке входящего потока в районе первых ~16 КБ не ждать длинного таймаута и оперативно переключаться на fallback-транспорты (WS/XHTTP).
2. **Добавить российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L37)**: включить отечественный DoH-эндпоинт в `DohResolvers` для сохранения резолвинга при фильтрации `1.1.1.1` / `8.8.8.8` / `cloudflare-dns.com`.
3. **Добавить независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне GitHub и jsDelivr (и вне зон `.RU`/`.РФ`).
4. **Ускорить калибровку MTU в [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: снизить задержку `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях) во избежание потерь первых пакетов на GTP/CGNAT.

---

## [29.11.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (28–29.11.2026): «обрыв после 16 КБ» на МТС (Red Atlas), сбои мобильных сетей РФ, ML-DPI на ТСПУ и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (28–29 ноября 2026)
- **Механизм «обрыва после 16 КБ» в сети МТС (28–29 ноября 2026, *Red Atlas*, `kod.ru`, `mentoday.ru`)**:
  - Исследователи проекта *Red Atlas* зафиксировали на мобильной сети **МТС** прицельную фильтрацию трафика к популярным зарубежным VPS-хостингам (**Hetzner, Vultr, DigitalOcean, Contabo, OVHcloud**): TCP-рукопожатие и TLS-handshake проходят успешно, но после передачи первых **~16 КБ** данных (одной полной TLS-записи) входящий поток принудительно обрывается, а в обратную сторону (клиент → сервер) зависания наступают в районе **32–36 КБ**.
  - У других операторов (например, «МегаФон») и на части дата-центров в то же время соединения проходили штатно, что указывает на поэтапную обкатку новых правил фильтрации на узлах ТСПУ.
- **Массовые сбои мобильного интернета по РФ (28–29 ноября 2026)**:
  - По данным мониторингов и СМИ (`news.ru`, `kod.ru`), 28–29 ноября продолжались перебои у **МТС, «МегаФона», «Билайна», Т2 и Yota** в Москве, Санкт-Петербурге, Свердловской, Новосибирской, Иркутской, Ростовской, Самарской, Нижегородской областях и Краснодарском крае (снижение скорости, таймауты, проблемы с мессенджерами и банковскими сервисами на фоне мер против БПЛА и перенастроек ТСПУ).
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443 (`ntc.party`, Habr)**:
  - ТСПУ продолжают сбрасывать или «замораживать» `TLS ClientHello` с расширением **Cloudflare ECH** (`encrypted_client_hello`) и активно применяют эвристический / ML-анализ (`JA3`/`JA4`, статистика длин первых пакетов, ритм параллельных handshake).
  - Порты **443** и **8443** контролируются равнозначно; типовой симптом фильтрации — успешный handshake и зависание/обрыв полезной нагрузки на первых 16–20 КБ.
  - На `ntc.party` и Хабре также отмечается перехват/фильтрация публичного DNS/DoH (`1.1.1.1`, `8.8.8.8`) и манипуляции с НСДИ.
- **WireGuard и Shadowsocks (`ntc.party`)**:
  - **WireGuard**: «чистый» протокол стабильно блокируется ТСПУ по статическим сигнатурам UDP-рукопожатия; выживают только обфусцированные модификации (например, *AmneziaWG*) или туннели с инкапсуляцией.
  - **Shadowsocks**: даже *Shadowsocks-2022* (Blake3) без маскирующего транспорта выявляется ML/эвристическим DPI по статистике потока.
- **YouTube, Discord, Roblox, Apple и Google**:
  - **YouTube и Discord**: сохраняются жёсткое замедление/ограничение YouTube и блокировка Discord; без обхода (VPN или обновлённых правил *Zapret*/*ByeDPI*) сервисы недоступны.
  - **Roblox**: после снятия прошлой блокировки в июне 2026 года платформа работает в штатном режиме; жалобы конца ноября 2026 носят локальный технический характер (сбои серверов игры или общие просадки мобильного интернета).
  - **Apple и Google**: тотальной блокировки экосистем нет, но сохраняются нестабильность вспомогательных API/CDN Google (на фоне замедления YouTube и сбоев `8.8.8.8`) и периодическое удаление VPN-приложений из App Store по требованиям РКН.
  - *Источники*: «ЗаТелеком» фиксирует деградацию и перегрузку аппаратных комплексов ТСПУ с веерными побочными сбоями; GlobalCheck отражает базовую связность, но не ловит «обрыв на 16 КБ»; «РосКомСвобода» ранее приостановила активную операционную работу в прежнем формате.
- **Падение эффективного Path MTU**:
  - На мобильных сетях (GTP + CGNAT) и ШПД с ТСПУ сохраняется подавление ICMP `Fragmentation Needed` и проблемы фрагментации; безопасный рабочий диапазон MTU — `1280–1360` байт (при `1420–1500` высок риск MTU blackhole после handshake).

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус `src/core/obxodka.Shared/Config/AppSecrets.cs`**: файл по указанному пути **отсутствует**. Актуальный класс `AppSecrets` находится в [`src/core/obxodka.Client/Security/AppSecrets.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Security/AppSecrets.cs) и хранит только SPKI-пины (`DirectServerSpkiPin`, `BackupPublicKeyHashes`), XOR-маскированный `InternalPfxPassword` и кодирование/декодирование `obx://`.
- **Статус `AllowedSniPool`**: полностью удалён из `src/`. В [`src/core/obxodka.Client/Core/Engine/SniEngine.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/SniEngine.cs) для прямого `ObxodkaStream` применяется **Zero-SNI** (`EffectiveSni = null`), а для WebSocket/XHTTP — собственные зеркала из `BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`. ECH (`0xfe0d`) не используется.
- **Смежные точки риска в конфигах**:
  - [`src/core/obxodka.Client/Config/DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs) (`DohResolvers`, строки 31–37): перечислены только зарубежные DoH (`cloudflare-dns.com`, `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve`), уязвимые к фильтрации ТСПУ.
  - [`src/core/obxodka.Client/Config/MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs) (`RemoteServersDiscoveryUrls`, строки 13–19): discovery `servers.json` зависит только от `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`.
  - [`src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs) (`ArmTrafficWatchdog`, строка 22): `ScheduleSmartMtuScan(4000)` ждёт 4 секунды на прямом `ObxodkaStream` (для edge-транспортов сразу вызывается `LockEdgeTransportMtu` с `1280`).
- **Рекомендуемые замены**:
  - Для `AllowedSniPool`: не возвращать пул публичных доменов (`*.apple.com`, `google.com`, `cloudflare-ech.com`) — сохранять Zero-SNI для прямого IP и собственные домены зеркал для WS/XHTTP.
  - Для `DnsDefaults.cs`: добавить российский DoH-резолвер (например, `https://common.dot.dns.yandex.net/dns-query`) как резерв при блокировке `cloudflare-dns.com` / `1.1.1.1` / `8.8.8.8`.
  - Для `MirrorConfig.cs`: добавить собственный discovery-URL вне GitHub/jsDelivr/Fastly.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Учитывать «обрыв после 16 КБ» (МТС / ТСПУ) при авто-переключении транспорта**: при успешном TLS-handshake и обрыве/таймауте после первых ~16–36 КБ на прямом `ObxodkaStream` к VPS (Hetzner/OVH/DO/Vultr) быстрее инициировать fallback на edge-зеркала (WS/XHTTP) и не тратить лишние ретраи на заблокированный 16-КБ-фильтром IP.
2. **Добавить российский DoH-резерв в [`DnsDefaults.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/DnsDefaults.cs#L31-L37)**: включить отечественный DoH-эндпоинт в `DohResolvers` для защиты резолвинга при фильтрации зарубежных DoH.
3. **Добавить независимый discovery-URL в [`MirrorConfig.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Config/MirrorConfig.cs#L13-L19)**: продублировать `servers.json` на собственном домене/зеркале вне `jsdelivr.net` и `raw.githubusercontent.com`.
4. **Сократить задержку [`OctopusEngine.MtuWatchdog.cs`](file:///c:/Users/irovb/code/obxodka/src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs#L22)**: снизить `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` на мобильных сетях), чтобы снизить потери первых пакетов на GTP/CGNAT.

---

## [29.11.2026 00:15 UTC+5] — Мониторинг за 24–48 часов (27–29.11.2026): массовые сбои мобильных сетей РФ, ML-DPI на ТСПУ, блокировка DoH/VPN-IP и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (27–29 ноября 2026)
- **Массовые региональные сбои мобильного интернета (27–28 ноября 2026)**:
  - По данным мониторингов и федеральных/региональных СМИ (News.ru, Fontanka, Mentoday, Info24) 27–28 ноября зафиксирована новая волна перебоев мобильной связи у **МТС, «МегаФона», «Билайна», Т2 (Tele2) / «Ростелекома»** в десятках субъектов РФ (Москва и МО, Санкт-Петербург и ЛО, Татарстан, Нижегородская, Самарская, Свердловская, Ростовская, Новосибирская, Челябинская области и др.).
  - Симптомы: падение передачи данных до 2G/«Е» или полное отсутствие интернета, сбои банковских приложений и навигации. Основные причины — оперативные ограничения при угрозах БПЛА и работе РЭБ, а также перенастройки и побочные эффекты узлов ТСПУ.
- **ML-аналитика ТСПУ, «заморозка» соединений и короткий срок жизни IP (`ntc.party`, Habr)**:
  - Подтверждается интеграция модулей машинного обучения в связку АСБИ+ТСПУ: в реальном времени анализируются паттерны соединений, частота параллельных TLS-рукопожатий и сетевые отпечатки (`JA3`/`JA4`), что приводит к мгновенным рейтлимитам, временному бану портов или «заморозке» потока.
  - Срок жизни одиночных зарубежных VPS (включая конфигурации *VLESS+REALITY*, *Hysteria 2*, *XHTTP*) сократился до нескольких часов — 1–3 суток; продолжаются волны блокировок подсетей и отдельных IP хостингов **Cloudflare, Hetzner, OVH, DigitalOcean**.
  - На фоне обновлений ПО ТСПУ в экспертном сообществе обсуждаются меры по прямому квотированию и принудительному замедлению зарубежного трафика не только на мобильных сетях, но и на фиксированном ШПД.
- **Блокировка DoH/DoT-резолверов (`ntc.party`)**:
  - Фиксируется системная фильтрация шифрованного DNS-трафика (**DoH**) к публичным зарубежным резолверам (**Google, Cloudflare, Quad9, OpenDNS**), а также локальные сбои *MTProto* и *AmneziaWG*.
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443**:
  - Сохраняется жёсткая блокировка **Cloudflare ECH** (принудительный сброс рукопожатий с `encrypted_client_hello` / `cloudflare-ech.com`).
  - Порты `443` и `8443` контролируются поведенческим DPI равнозначно; любое отклонение от стандартного браузерного ритма и частоты параллельных handshake быстро маркируется как туннель.
- **Статус протоколов и сервисов (27–29 ноября 2026)**:
  - **WireGuard**: «чистый» WireGuard практически мгновенно блокируется по статическим сигнатурам; работоспособны только глубоко обфусцированные варианты или инкапсуляция.
  - **Shadowsocks**: классические и неструктурированные потоки выявляются эвристиками и ML-DPI с быстрой блокировкой IP-адреса сервера.
  - **YouTube и Discord**: остаются под жёсткими ограничениями; без средств обхода доступ отсутствует, а локальные DPI-утилиты (*Zapret*, *ByeDPI*) требуют регулярного обновления конфигураций.
  - **Roblox**: остаётся заблокированным или крайне нестабильно работающим на большинстве российских провайдеров.
  - **Apple и Google**: тотальной блокировки ключевых экосистем (App Store, Google Play, поиск, почта) не вводилось, однако на фоне фильтрации ТСПУ и блокировки DoH периодически возникают проблемы с загрузкой обновлений и сервисами на базе зарубежных облачных CDN (Google Cloud, AWS и др.).
  - *Примечание по источникам*: GlobalCheck используется для оперативной проверки доступности узлов по РФ, «ЗаТелеком» освещает аппаратные и маршрутизационные детали работы ТСПУ; проект «РосКомСвобода» приостановил активную деятельность в прежнем формате осенью 2025 года.
- **Падение эффективного Path MTU (мобильные сети и ШПД)**:
  - На мобильных сетях (GTP + CGNAT) и ШПД с фильтрацией ТСПУ стандартный MTU `1420–1500` продолжает провоцировать MTU blackhole после handshake; стабильный рабочий диапазон — `1280–1360` байт.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус файла**: `src/core/obxodka.Shared/Config/AppSecrets.cs` отсутствует. Актуальный класс находится в `src/core/obxodka.Client/Security/AppSecrets.cs` и хранит только `DirectServerSpkiPin`, `BackupPublicKeyHashes`, XOR-маскировку `InternalPfxPassword` и кодирование/декодирование `obx://`.
- **Статус `AllowedSniPool`**: полностью удалён из `src/`. В `src/core/obxodka.Client/Core/Engine/SniEngine.cs` для прямого `ObxodkaStream` применяется **Zero-SNI** (`EffectiveSni = null`), а для `ObxodkaWebSocket` / `ObxodkaXhttp` — домены зеркал из `BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`. Расширение ECH (`0xfe0d`) не формируется.
- **Что уже защищено в коде**:
  - `src/core/obxodka.Client/Config/DiagnosticEndpoints.cs`: используются внутрироссийские узлы (`ya.ru`, `77.88.8.8`, `vk.com`, `speedtest.selectel.ru`, `mirror.yandex.ru`).
  - `src/core/obxodka.Client/Core/Engine/OctopusEngine.Uplink.cs` (строки 70–83): при отказе `1.1.1.1:443` уже реализован fallback на `77.88.55.242:443` (Яндекс).
  - `src/core/obxodka.Shared/MtuEngine/SmartMtuEngine.cs` (строка 7): стартовый `InitialMtu` установлен в `1360` (а на edge-транспортах `LockEdgeTransportMtu` фиксирует `1280`).
- **Уязвимые домены и параметры в смежных конфигах**:
  - `src/core/obxodka.Client/Config/DnsDefaults.cs` (`DohResolvers`, строки 31–37): список состоит только из зарубежных DoH (`https://cloudflare-dns.com/dns-query`, `https://dns.adguard.com/dns-query`, `https://1.1.1.1/dns-query`, `https://8.8.8.8/resolve`), которые активно блокируются ТСПУ.
  - `src/core/obxodka.Client/Config/MirrorConfig.cs` (`RemoteServersDiscoveryUrls`, строки 13–19): обновление `servers.json` завязано только на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`.
  - `src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs` (строка 22): `ScheduleSmartMtuScan(4000)` на прямом `ObxodkaStream` откладывает калибровку MTU на 4 секунды.
- **Рекомендуемые замены**:
  - Для `AllowedSniPool`: замены не требуются — сохранять **Zero-SNI** для прямого Origin IP и собственные домены зеркал для WS/XHTTP (не использовать `*.apple.com`, `google.com`, `cloudflare-ech.com`).
  - В `DnsDefaults.cs`: добавить российский DoH-резолвер (например, `https://common.dot.dns.yandex.net/dns-query`) и использовать его как резерв при блокировке зарубежных DoH.
  - В `MirrorConfig.cs`: добавить собственный независимый discovery-URL вне `jsdelivr.net` и `raw.githubusercontent.com`.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Добавить российский DoH-резерв в `DnsDefaults.cs`**: в `src/core/obxodka.Client/Config/DnsDefaults.cs` (`DohResolvers`, строки 31–37) включить отечественный DoH-эндпоинт (например, Яндекс DNS DoH) и обеспечить быстрый fallback при блокировке `cloudflare-dns.com`, `1.1.1.1` и `8.8.8.8`.
2. **Резервировать discovery серверов в `MirrorConfig.cs`**: в `src/core/obxodka.Client/Config/MirrorConfig.cs` (`RemoteServersDiscoveryUrls`, строки 13–19) добавить собственный зеркальный URL для `servers.json` вне контура GitHub/jsDelivr/Fastly.
3. **Сократить задержку `MtuWatchdog` для прямого `ObxodkaStream`**: в `src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs` (`ArmTrafficWatchdog`, строка 22) уменьшить паузу `ScheduleSmartMtuScan(4000)` до `1500–2000` мс (или стартовать с `1280` при детектировании мобильной сети), чтобы не терять первые секунды сессии в MTU blackhole на GTP/CGNAT.

---

## [27.11.2026 23:30 UTC+5] — Мониторинг за 24–48 часов (25–27.11.2026): ночные сбои мобильных сетей РФ, блокировки VPS и DoH/DoT, «эффект 16 КБ» и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (25–27 ноября 2026)
- **Регулярные ночные и региональные сбои мобильного и ШПД-интернета (25–27 ноября 2026)**:
  - По данным мониторингов («Сбой.рф», DownDetector) и региональных СМИ («Фонтанка», News.ru и др.) 25–27 ноября зафиксирована очередная серия массовых перебоев у **МТС, «МегаФона», «Билайна», Т2 (Tele2)** и **«Ростелекома»** в Москве, Санкт-Петербурге и Ленобласти, Краснодарском крае, Свердловской, Нижегородской, Новосибирской и ряде других областей.
  - В ночь на 27 ноября зафиксирован резкий всплеск жалоб у абонентов **МТС** в Петербурге и Ленобласти (пропадание мобильного интернета и сбои голосовой связи). Основные причины — превентивные ограничения передачи данных в периоды угроз БПЛА / работы ПВО, локальные повреждения линий связи, а также перенастройки и побочные эффекты работы узлов ТСПУ.
- **Усиление блокировок зарубежных VPS, «эффект 16 КБ» и поведенческий DPI (`ntc.party`, Habr, ЗаТелеком)**:
  - На форуме `ntc.party` и в публикациях на Хабре в конце ноября продолжают фиксироваться массовые случаи полной блокировки IP зарубежных VPS и хостинг-провайдеров (**Cloudflare, Hetzner, OVH, DigitalOcean**), а также точечные баны портов и «заморозки» соединений после первых **~16 КБ** трафика (`16кб блокировки`).
  - Отмечается развитие ML-аналитики на связке АСБИ+ТСПУ: системы выявляют туннели (включая *VLESS+REALITY*, *Hysteria 2*) по статистике длин пакетов, асимметрии потока и ритму служебных таймингов, сокращая срок жизни «нетипичных» IP до часов — 1–3 дней.
- **Блокировка DoH / DoT-резолверов (`ntc.party`)**:
  - Участники `ntc.party` фиксируют усиление фильтрации зашифрованного DNS-трафика (**DoH/DoT**) к ведущим зарубежным резолверам (**Google, Cloudflare, Quad9, OpenDNS**), что нарушает штатный резолвинг доменов при старте подключений.
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443**:
  - Сохраняется жёсткая сигнатурная фильтрация **Cloudflare ECH** (внешний SNI `cloudflare-ech.com` + расширение `encrypted_client_hello`) с тихим сбросом пакетов без `TCP RST`.
  - Порты `443` и `8443` на мобильных сетях (CGNAT) и ШПД контролируются равнозначно: любое отклонение от браузерных паттернов TLS или аномалия в ритме/размерах пакетов на `8443` ведёт к сбросу (`TCP RST`) или троттлингу.
- **Статус протоколов и сервисов (25–27 ноября 2026)**:
  - **WireGuard**: «чистый» WireGuard практически полностью заблокирован по статической сигнатуре handshake на всех крупных операторах; работают только обфусцированные варианты (AmneziaWG и др.) или инкапсуляция.
  - **Shadowsocks**: неструктурированные потоки без маскировки под HTTPS быстро выявляются эвристиками и поведенческим DPI.
  - **YouTube и Discord**: остаются под жёсткими ограничениями (отсутствие в НСДИ / замедление YouTube и блокировка Discord); при использовании локальных DPI-утилит (*Zapret*, *ByeDPI*) стабильность снижается из-за «16 КБ» фильтров и деградации мобильных каналов.
  - **Roblox**: сохраняются периодические сбои подключения к игровым серверам на фоне фильтрации CDN-пулов и мобильных ограничений.
  - **Apple и Google**: тотальной блокировки нет, но фиксируются сбои DoH/DoT (`8.8.8.8`), а также нестабильность отдельных API и сервисов на мобильных сетях при общих ограничениях передачи данных.
  - *Примечание по источникам*: проект «РосКомСвобода» ранее прекратил активную операционную деятельность; мониторинг GlobalCheck фиксирует базовую доступность доменов/IP, но не отражает деградацию скорости, «эффект 16 КБ» и ночные ограничения мобильного интернета.
- **Падение эффективного Path MTU (`ntc.party`, мобильные и ШПД-сети)**:
  - На мобильных сетях (GTP + CGNAT) и ШПД (PPPoE/VLAN) с фильтрацией ТСПУ сохраняется подавление ICMP `Fragmentation Needed` и проблемы с фрагментацией IP-пакетов. При MTU `1420–1500` соединения уходят в **MTU blackhole** сразу после handshake; рабочие значения на проблемных трассах — `1280–1360` байт.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус файла и пула**: файл `src/core/obxodka.Shared/Config/AppSecrets.cs` в репозитории отсутствует. Актуальный класс находится в `src/core/obxodka.Client/Security/AppSecrets.cs` и содержит только `BackupPublicKeyHashes`, XOR-маскированный ключ `s_obfuscatedSecret` (`InternalPfxPassword`) и обфускацию `obx://` (`EncodeObfuscatedEndpoint` / `DecodeObfuscatedEndpoint`).
- **Статус `AllowedSniPool`**: полностью удалён из `src/`. В `src/core/obxodka.Client/Core/Engine/SniEngine.cs` для прямого `ObxodkaStream` применяется **Zero-SNI** (`EffectiveSni = null`), а для `ObxodkaWebSocket` / `ObxodkaXhttp` — домены зеркал из `BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain`. Расширение ECH (`0xfe0d`) в `src/` не формируется.
- **Прогресс по прошлым рекомендациям (уже исправлено в коде)**:
  - В `src/core/obxodka.Client/Config/DiagnosticEndpoints.cs` удалены `www.google.com/generate_204` и `proof.ovh.net` — оставлены внутрироссийские узлы (`ya.ru`, `77.88.8.8`, `vk.com`, `speedtest.selectel.ru`, `mirror.yandex.ru`).
  - В `src/core/obxodka.Shared/MtuEngine/SmartMtuEngine.cs` стартовый `InitialMtu` снижен с `1420` до `1360`.
  - В `ObxodkaWebSocketTransport.Pumps.cs` (строки 247–248) и `ObxodkaXhttpTransport.cs` (строки 748–749) включён ранний анти-ML паддинг в окне `ObxodkaFraming.EarlyStageWindowBytes` (`isEarly`), а в `ObxodkaXhttpTransport.PingLoopAsync` (строка 941) добавлен джиттер `jitteredDelayMs`.
- **Оставшиеся уязвимые домены и резолверы в конфигах**:
  - `src/core/obxodka.Client/Config/DnsDefaults.cs`: `DohResolvers` открывается с `https://cloudflare-dns.com/dns-query`, далее `dns.adguard.com`, `1.1.1.1/dns-query`, `8.8.8.8/resolve` — все они подвержены свежим блокировкам DoH/DoT в РФ (включая `1.1.1.1:443` в `OctopusEngine.Uplink.cs`, строка 70).
  - `src/core/obxodka.Client/Config/MirrorConfig.cs`: `RemoteServersDiscoveryUrls` по-прежнему опирается только на зарубежные CDN/GitHub (`cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net`).
- **Рекомендуемые замены**:
  - Сохранять **Zero-SNI** для прямого Origin IP (никаких подставных `*.apple.com`, `google.com`, `cloudflare-ech.com`).
  - В `DnsDefaults.cs` добавить в `DohResolvers` внутрироссийский DoH-резолвер (например, Яндекс DNS DoH `https://common.dot.dns.yandex.net/dns-query`) с высоким приоритетом при сбоях зарубежных DoH, а в `OctopusEngine.Uplink.cs` не полагаться исключительно на `1.1.1.1:443`.
  - В `MirrorConfig.cs` добавить резервный discovery-URL для `servers.json` на собственном зеркале/API вне контура GitHub/jsDelivr/Fastly.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Резервировать DoH и uplink-проверки от блокировки зарубежных резолверов**: в `src/core/obxodka.Client/Config/DnsDefaults.cs` (`DohResolvers`, строки 31–37) добавить российский DoH-резерв (и не ставить `cloudflare-dns.com` единственным/безальтернативным первым шагом при недоступности Cloudflare), а в `src/core/obxodka.Client/Core/Engine/OctopusEngine.Uplink.cs` (строка 70) добавить fallback-цель помимо `1.1.1.1:443` (например, `77.88.8.8:443`).
2. **Добавить независимый discovery-эндпоинт в `MirrorConfig.cs`**: в `src/core/obxodka.Client/Config/MirrorConfig.cs` (`RemoteServersDiscoveryUrls`, строки 13–19) включить собственное зеркало/API вне `jsdelivr.net` и `raw.githubusercontent.com` на случай волновых TLS-сбоев зарубежных CDN.
3. **Ускорить реакцию `MtuWatchdog` при мобильных просадках до `1280`**: в `src/core/obxodka.Client/Core/Engine/OctopusEngine.MtuWatchdog.cs` (`ArmTrafficWatchdog`, строка 22) `ScheduleSmartMtuScan(4000)` по-прежнему ждёт 4 секунды на прямом `ObxodkaStream`. При частых мобильных ограничениях (GTP/CGNAT) рассмотреть сокращение задержки до `1500–2000` мс или старт с `1280` при детектировании мобильной сети.

---

## [24.11.2026 19:45 UTC+5] — Мониторинг за 24–48 часов (22–24.11.2026): массовые сбои мобильных сетей РФ, деградация DPI-обхода, фильтрация ECH/SNI/MTU и аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (22–24 ноября 2026)
- **Массовые ограничения и сбои мобильного и ШПД-интернета (22–24 ноября 2026)**:
  - По данным мониторингов («Сбой.рф», DownDetector) и региональных сообщений 22–24 ноября зафиксирована новая волна перебоев связи в десятках субъектов РФ (Москва, Санкт-Петербург, Новосибирская, Свердловская, Нижегородская, Самарская, Челябинская области, Краснодарский край, Татарстан и др.) у операторов **МТС, «МегаФон», «Билайн», Т2 (Tele2), Yota** и на сетях **«Ростелекома»**.
  - Проявления: полное пропадание мобильной передачи данных либо падение скорости до долей Мбит/с, зависания приложений, банковских сервисов и навигации. Основные причины — превентивные ограничения БС и пропускной способности при режимах воздушной/беспилотной опасности, а также перегрузка и перенастройки фильтрации на узлах ТСПУ.
- **Поведенческий DPI, «эффект 16 КБ» и короткий срок жизни IP (Habr, `ntc.party`, ЗаТелеком)**:
  - Сохраняется активная работа поведенческого и ML-анализа на узлах ТСПУ: отслеживаются отпечатки TLS (`JA3`/`JA4`), распределение длин пакетов, ритм соединений и окно первых ~16 КБ трафика после рукопожатия, после чего подозрительные потоки замораживаются или режутся.
  - Сроки жизни IP-адресов зарубежных VPS (например, Hetzner и др.) при шаблонной настройке одиночных туннелей сократились до нескольких часов — 1–3 дней; отмечаются точечные блокировки конкретных IP при сохранении доступности соседних адресов подсети.
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443**:
  - На `ntc.party` и Хабре подтверждается жёсткая фильтрация **Cloudflare ECH**: при наличии внешнего SNI `cloudflare-ech.com` и расширения `encrypted_client_hello` ТСПУ выполняет тихий сброс (`drop` / blackhole без `TCP RST`), что приводит к ~минутному зависанию до fallback.
  - Продолжаются регулярные и волновые сбои/блокировки пулов IP зарубежных CDN и хостингов (Cloudflare, Hetzner, OVH и др.). Порты `443` и `8443` находятся под равнозначным L7/поведенческим контролем ТСПУ.
- **Статус протоколов и сервисов (22–24 ноября 2026)**:
  - **WireGuard**: «чистый» WireGuard практически полностью блокируется на этапе первичного UDP handshake по статическим сигнатурам; жизнеспособны только обфусцированные модификации (например, AmneziaWG с junk-пакетами) или инкапсуляция в маскирующий транспорт.
  - **Shadowsocks**: классические и неструктурированные потоки без обёрток под легитимный веб-трафик быстро выявляются эвристиками, корреляционным анализом и повторными отпечатками `JA3`.
  - **YouTube и Discord**: сохраняются официальные ограничения и блокировки; 23–24 ноября на фоне общего ухудшения сетей и ужесточения фильтрации ТСПУ пользователи массово сообщали о потере стабильности даже при использовании локальных утилит DPI-обхода (*Zapret*, *ByeDPI*, прокси — скачки пинга и разрывы).
  - **Roblox**: продолжаются периодические сбои подключения к серверам (включая ошибку `277` и долгую загрузку), усиливающиеся на фоне фильтрации CDN и региональных деградаций связи.
  - **Apple и Google**: тотальной блокировки на проводном ШПД не зафиксировано, однако на мобильном интернете 23–24 ноября наблюдаются нестабильность, задержки и отказы отдельных сервисов/API из-за общих ограничений передачи данных. Дополнительно в этот период фиксировались сбои доступа к игровым серверам *Rockstar Games* и *Steam*.
  - *Примечание по источникам*: в сводках правозащитного и телеком-мониторинга (включая публикации «Роскомсвободы», «ЗаТелеком» и GlobalCheck) отмечаются дальнейшее расширение реестров/внесудебных блокировок, рост нагрузки и сбоев в работе ТСПУ (вплоть до кратковременных переходов в `bypass` при перегрузках) и деградация качества связи для абонентов.
- **Падение эффективного Path MTU (`ntc.party`, ЗаТелеком)**:
  - Из-за каскадной инкапсуляции (GTP у мобильных операторов, PPPoE/VLAN на ШПД) и промежуточных узлов ТСПУ некалиброванный или завышенный MTU (`1420–1500`) продолжает провоцировать «залипание» соединений после handshake и ломает стратегии десинхронизации/обхода без динамической подгонки под реальный MSS.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Статус файла и пула**: файл `src/core/obxodka.Shared/Config/AppSecrets.cs` в репозитории отсутствует. Актуальный класс расположен в `src/core/obxodka.Client/Security/AppSecrets.cs` и содержит только `BackupPublicKeyHashes`, XOR-маскированный пароль PFX (`s_obfuscatedSecret`, `s_secretMask`, `InternalPfxPassword`) и методы обфускации `obx://` (`EncodeObfuscatedEndpoint` / `DecodeObfuscatedEndpoint`).
- **Статус `AllowedSniPool`**: полностью удалён из `src/` (встречается только в исторических отчётах `docs/`).
  - В `src/core/obxodka.Client/Core/Engine/SniEngine.cs` для прямого `ObxodkaStream` (и прямых узлов) используется **Zero-SNI** (`EffectiveSni = null` в `ResolveTransportStrategy` и `TargetSni: null` в `BuildProtocolRotationRing`), перебор портов `[443, 8443, 2053]` (`BuildStreamCandidates`) и ротация профилей `TlsBrowserProfile`.
  - Для облачного щита (`ObxodkaWebSocket` / `ObxodkaXhttp`) используются реальные домены зеркал из `BootstrapConfig.Mirrors` и `AppConfig.PrimaryDomain` с приоритетом альтернативных пулов в `GetPrioritizedMirrorHosts()`.
  - В `src/core/obxodka.Shared/Stealth/ClientHello/ChromiumHello.cs` расширение TLS ECH (`0xfe0d`) не формируется (в `src/` отсутствует).
- **Уязвимые сторонние домены в смежных конфигах**:
  - `src/core/obxodka.Client/Config/DiagnosticEndpoints.cs`: `PingEndpoints` содержит `https://www.google.com/generate_204`, а `SpeedTestDownloadCandidates` — `https://proof.ovh.net/files/100Mb.dat` (подвержены мобильной деградации, фильтрации и троттлингу ТСПУ).
  - `src/core/obxodka.Client/Config/MirrorConfig.cs`: `RemoteServersDiscoveryUrls` опирается исключительно на `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` (уязвимы к волновым сбоям TLS на зарубежных CDN).
- **Рекомендуемые замены и политика доменов**:
  - Не возвращать чужие SNI (`*.apple.com`, `www.google.com`, `dl.google.com`, `gitlab.com`, `epicgames.com`, `cloudflare-ech.com`) на прямые VPS IP — сохранять **Zero-SNI** для прямого Origin IP и собственные домены на альтернативных Edge-пулах для WS/XHTTP.
  - В `DiagnosticEndpoints.cs` убрать или вынести в последний fallback `www.google.com/generate_204` и `proof.ovh.net`, оставив приоритет внутрироссийским узлам (`https://ya.ru/favicon.ico`, `https://77.88.8.8/`, `https://speedtest.selectel.ru/100MB`, `https://mirror.yandex.ru/debian/ls-lR.gz`; при необходимости добавить нейтральный РФ-чекер уровня `https://vk.com/favicon.ico`).
  - В `MirrorConfig.cs` добавить резервный discovery-URL для `servers.json` вне контура GitHub/Fastly/jsDelivr (собственное зеркало/API).

### 3. Конкретные действия для кодовой базы Obxodka
1. **Включить Early-Stage 16 КБ паддинг в WS и XHTTP**: в `src/core/obxodka.Client/Core/Transports/Stream/ObxodkaStreamTransport.Duplex.cs` (строки 307–309) учитывается окно `ObxodkaFraming.EarlyStageWindowBytes` (`isEarly`), тогда как в `src/core/obxodka.Client/Core/Transports/WebSocket/ObxodkaWebSocketTransport.Pumps.cs` (строка 249) и `src/core/obxodka.Client/Core/Transports/Xhttp/ObxodkaXhttpTransport.cs` (строка 729) `ObxodkaFraming.CalculatePaddingLength(cmd, payloadLength, SmartMtuEngine.CurrentMtu)` вызывается без `isEarlySession`. Необходимо считать переданные байты стартового окна и передавать `isEarlySession` в обоих транспортах.
2. **Убрать фиксированный 5-секундный маяк в XHTTP**: в `src/core/obxodka.Client/Core/Transports/Xhttp/ObxodkaXhttpTransport.cs` (`PingLoopAsync`, строка 813) используется константный `Task.Delay(5000, ct)`. Добавить случайный джиттер (например, `4200–7200` мс) для защиты от поведенческого DPI.
3. **Снизить стартовый `InitialMtu` для прямого `ObxodkaStream`**: в `src/core/obxodka.Shared/MtuEngine/SmartMtuEngine.cs` (строка 7) задан `InitialMtu = 1420`, а `OctopusEngine.MtuWatchdog.cs` (`ArmTrafficWatchdog`, строка 22) откладывает `ScheduleSmartMtuScan(4000)` на 4 секунды. Понизить `InitialMtu` до `1340–1360` или стартовать с `DefaultMtu = 1280` с быстрой эскалацией вверх, чтобы избежать 4-секундного MTU blackhole на мобильных сетях.
4. **Обновить `DiagnosticEndpoints.cs` и `MirrorConfig.cs`**: исключить или понизить приоритет `www.google.com/generate_204` и `proof.ovh.net` в `DiagnosticEndpoints.cs` и добавить резервный discovery-эндпоинт вне GitHub/Fastly/jsDelivr в `MirrorConfig.cs`.

---

## [21.11.2026 17:05 UTC+5] — Мониторинг за 24–48 часов (19–21.11.2026): поведенческий DPI и карантин IP, региональные сбои мобильных сетей РФ, аудит `AppSecrets.cs` / `AllowedSniPool`

### 1. Сетевые инциденты, фильтрация ТСПУ и действия РКН (19–21 ноября 2026)
- **Поведенческий анализ DPI и «карантин» зарубежных IP (Habr, 19.11.2026)**:
  - В техническом разборе на Хабре (*«Как DPI обнаруживает твой VPN?»*, 19.11.2026) и сопутствующих дискуссиях зафиксирован переход ТСПУ к агрессивному статистическому профилированию потоков без расшифровки: отслеживаются устойчивая асимметрия трафика (входящий поток в 10–20 раз больше исходящего при видео/загрузках), распределение длин пакетов и ритмичность служебных таймингов.
  - После срабатывания эвристики или на фоне ML-модуля АСБИ+ТСПУ новые IP-адреса зарубежных VPS отправляются в карантин и точечно блокируются в горизонте от нескольких часов до 1–3 суток, тогда как соседние адреса в подсети могут временно оставаться доступными.
- **Массовые региональные сбои мобильного и ШПД-интернета (20–21 ноября 2026)**:
  - По данным мониторингов («Сбой.рф», DownDetector) 20–21 ноября зафиксированы повторные волны жалоб на сбои у МТС, «Билайн», «МегаФон», Т2 (Tele2) и «Ростелеком» (Москва, Санкт-Петербург и Ленобласть, Краснодарский край, Новосибирская, Свердловская, Самарская, Ростовская области).
  - Основные причины: превентивное ограничение мобильной передачи данных / перевод на «белые списки» в периоды угроз БПЛА, а также перегрузки и перенастройки узлов ТСПУ (что подтверждают оценки канала «ЗаТелеком» о природе сетевых аномалий).
- **TLS SNI / ClientHello, Cloudflare ECH и порты 443 / 8443**:
  - На `ntc.party` и Хабре подтверждается устойчивая сигнатурная фильтрация **Cloudflare ECH**: ТСПУ тихо сбрасывает пакеты (packet drop без TCP RST) по TCP `443`/`8443` и UDP/QUIC при наличии в `ClientHello` связки внешнего SNI `cloudflare-ech.com` и расширения `encrypted_client_hello`.
  - Сохраняются **Cross-SNI Discrepancy** (блокировка при несоответствии публичного SNI и ASN/IP зарубежного хостинга), JA3/JA4-профилирование и **Active Probing** на портах `443` и `8443`. Порт `8443` находится под тем же контролем ТСПУ (шейпинг и сбросы при выявлении аномалий).
- **Статус протоколов и сервисов**:
  - **WireGuard**: «чистый» WireGuard практически повсеместно блокируется на этапе первичного 148-байтного UDP handshake (включая попытки переноса на порт `443`); работают только обфусцированные модификации (например, AmneziaWG с junk-пакетами или туннелирование поверх маскирующего транспорта).
  - **Shadowsocks / SS-2022**: неструктурированные зашифрованные потоки без обёрток под легитимный HTTPS быстро детектируются эвристиками и замораживаются.
  - **YouTube и Discord**: YouTube остаётся под жёстким замедлением и блокировкой QUIC/HTTP/3 с фильтрацией TLS/SNI; Discord полностью заблокирован (API и голосовой RTC UDP).
  - **Roblox**: фиксируются периодические волны сбоев входа, голосового чата и недоступности отдельных пулов адресов под фильтрацией ТСПУ.
  - **Apple и Google**: тотальной блокировки нет, но сохраняются локальные сбои при обновлении правил ТСПУ (в т.ч. по DoH/DoT и общим CDN-пулам), а также риски давления по линии реестра ОРИ.
  - *Примечание по источникам*: проект «РосКомСвобода» ранее прекратил активную операционную деятельность; мониторинг GlobalCheck фиксирует базовую доступность IP/доменов, но не отражает деградацию скорости и выборочный троттлинг поддоменов.
- **Падение эффективного Path MTU и наращивание буферизации ТСПУ**:
  - Из-за многослойной инкапсуляции (GTP у сотовых операторов, PPPoE/VLAN у ШПД, маршрутизация через ТСПУ) реальный Path MTU на проблемных мобильных и проводных трассах проседает до `1280–1360` байт, провоцируя MTU blackhole после handshake при завышенном MTU (`1420–1500`).
  - Отдельно отмечается рост буферизации на узлах ТСПУ для сборки тривиальной фрагментации пакетов.

### 2. Аудит `AppSecrets.cs` и `AllowedSniPool`
- **Расположение и содержимое**: файл `src/core/obxodka.Shared/Config/AppSecrets.cs` отсутствует; актуальный класс находится в `src/core/obxodka.Client/Security/AppSecrets.cs` и содержит только `BackupPublicKeyHashes`, XOR-маскированный пароль PFX (`s_obfuscatedSecret`) и методы `EncodeObfuscatedEndpoint` / `DecodeObfuscatedEndpoint` (`obx://`).
- **Статус `AllowedSniPool`**: пул подставных SNI-доменов **полностью удалён** из кодовой базы (`src/`). В `src/core/obxodka.Client/Core/Engine/SniEngine.cs` для прямых соединений (`ObxodkaStream` / прямой `ObxodkaXhttp`) применяется режим **Zero-SNI** (`EffectiveSni = null`), а для облачных транспортов (`ObxodkaWebSocket` / `ObxodkaXhttp`) — реальные домены зоны/зеркал из `BootstrapConfig.Mirrors` с приоритетом альтернативных пулов перед `AppConfig.PrimaryDomain`. Генератор `src/core/obxodka.Shared/Stealth/ClientHello/ChromiumHello.cs` не добавляет расширение ECH.
- **Проверенные сторонние домены в смежных конфигах**:
  - `src/core/obxodka.Client/Config/MirrorConfig.cs`: `RemoteServersDiscoveryUrls` использует `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` (уязвимы к волновым сбоям TLS на Fastly/GitHub/Cloudflare).
  - `src/core/obxodka.Client/Config/DiagnosticEndpoints.cs`: `PingEndpoints` содержит `https://www.google.com/generate_204`, а `SpeedTestDownloadCandidates` — `https://proof.ovh.net/files/100Mb.dat` (подвержены фильтрации и троттлингу ТСПУ).
- **Надёжные замены и политика доменов**:
  - **Запрещено использовать в SNI/диагностике**: `*.apple.com`, `www.google.com` / `dl.google.com`, `gitlab.com`, `epicgames.com`, `cloudflare-ech.com`, `proof.ovh.net`, а также любой чужой SNI на IP зарубежных VPS (Cross-SNI риск).
  - **Надёжная конфигурация**: сохранять **Zero-SNI** для прямого Origin IP и собственные валидные домены на альтернативных Edge-пулах; для проверки доступности сети и замера скорости в РФ опираться на внутрироссийские узлы (`ya.ru`, `77.88.8.8`, `speedtest.selectel.ru`, `mirror.yandex.ru`), заменив `www.google.com/generate_204` и понизив/убрав `proof.ovh.net`, а в `MirrorConfig.cs` добавить резервный discovery-эндпоинт вне Fastly/GitHub/Cloudflare.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Передать признак стартового окна 16 КБ (`isEarlySession`) в WS и XHTTP транспорты**: в `ObxodkaStreamTransport.Duplex.cs` (строки 302–304) используется `ObxodkaFraming.EarlyStageWindowBytes` (16 384 Б), тогда как в `ObxodkaWebSocketTransport.Pumps.cs` (строка 244) и `ObxodkaXhttpTransport.cs` (строка 724) вызывается `ObxodkaFraming.CalculatePaddingLength(cmd, payloadLength, SmartMtuEngine.CurrentMtu)` без `isEarlySession`. Необходимо считать байты стартового окна и включать ранний паддинг в обоих облачных транспортах против поведенческого/ML DPI.
2. **Рандомизировать интервал heartbeat в XHTTP**: в `ObxodkaXhttpTransport.PingLoopAsync` (строка 808) задан строгий `Task.Delay(5000, ct)`. Добавить случайный джиттер (например, `4200–7200` мс), чтобы убрать периодический маркер 5-секундных маяков.
3. **Снизить стартовый `InitialMtu` для прямого `ObxodkaStream`**: в `SmartMtuEngine.cs` (строка 7) задано `InitialMtu = 1420`, а `OctopusEngine.MtuWatchdog.cs` (`ArmTrafficWatchdog`, строка 22) запускает `ScheduleSmartMtuScan(4000)` только через 4 секунды. Снизить `InitialMtu` до `1340–1360` или стартовать с `DefaultMtu = 1280` с быстрой эскалацией вверх, чтобы исключить 4-секундный MTU blackhole на мобильных сетях.
4. **Обновить `DiagnosticEndpoints.cs` и `MirrorConfig.cs`**: убрать или понизить приоритет `www.google.com/generate_204` и `proof.ovh.net` в `DiagnosticEndpoints.cs`, добавить резервный discovery-URL вне контура Fastly/GitHub/Cloudflare в `MirrorConfig.cs`.

---

## [20.11.2026 15:30 UTC+5] — Анализ за последние 24–48 часов: Запуск ML-модуля АСБИ+ТСПУ, массовый TLS-сбой Epic Games/GitLab/Riot, деградация связи в РФ и аудит SNI-стратегии Obxodka

### 1. Выявленные сетевые инциденты и действия РКН/ТСПУ (18–20 ноября 2026)
- **Интеграция ИИ/ML-классификатора в систему АСБИ и ТСПУ**:
  - В середине ноября 2026 года стало известно (по паспорту программы цифровой трансформации РКН на 2026–2028 гг.), что ведомство внедрило отечественную модель машинного обучения в систему **АСБИ** (бюджет 2,27 млрд рублей), работающую в связке с узлами **ТСПУ**.
  - Модель анализирует зашифрованный трафик по косвенным поведенческим признакам без расшифровки: распределение длин пакетов, периодичность/паузы (ритм маяков), длительность сессий, симметрию входящего и исходящего потоков и характеристики целевых серверов. Эксперты отмечают рост риска ложных срабатываний на легитимных облачных и корпоративных сервисах.
- **Массовый сбой и обрывы TLS на ТСПУ (18–19 ноября 2026)**:
  - С 18 ноября пользователи по всей России массово столкнулись с недоступностью **Epic Games** (официальный сайт, Epic Games Store, лаунчер, Fortnite, Fab), **League of Legends** (Riot Games) и платформы разработки **GitLab** (`gitlab.com`, обрыв рукопожатия с ошибкой `The TLS connection was non-properly terminated`), а также с точечными сбоями по части IP-адресов Cloudflare.
  - Технические разборы на Хабре подтвердили, что серверы зарубежных платформ работали штатно — обрыв соединений происходил на оборудовании ТСПУ внутри российских сетей.
- **Масштабная нестабильность мобильного и ШПД-интернета (утро 20 ноября 2026)**:
  - Ночью и утром 20 ноября зафиксирован резкий всплеск жалоб в Санкт-Петербурге, Ленинградской области и ряде других регионов РФ на нестабильность мобильного и проводного доступа: соединения к зарубежным узлам обрываются «через раз», наблюдались сопутствующие сбои онлайн-сервисов (включая финансовые).
- **Усиление «эффекта 16 КБ» и блокировки подсетей/AS**:
  - ТСПУ стабильно применяет порог ранней инспекции (первые ~13–16 КБ или ~25 пакетов сессии), достаточный для снятия TLS/uTLS-отпечатка и энтропии потока, после чего сессия замораживается (`TX > 0, RX = 0`) либо сбрасывается через `TCP RST`.
  - Срок жизни новых зарубежных VPS IP при использовании классических схем обхода (включая `VLESS+REALITY` поверх чистого TCP) сократился до часов — 1–3 суток; всё чаще блокируются целые подсети и автономные системы (AS) зарубежных хостингов.
- **TLS SNI, Cloudflare ECH и порты 443 / 8443**:
  - Сохраняется активная фильтрация незашифрованного `SNI` (`TCP_OK + TLS_FAILED`) и целенаправленное подавление расширений **Cloudflare ECH** (`cloudflare-ech.com`) на портах `443` и `8443`. Переход на порт `8443` без изменения L7/поведенческого профиля не защищает от ТСПУ, поскольку анализ выполняется независимо от номера порта.
- **Статус протоколов и сервисов (WireGuard, Shadowsocks, Apple, Google, YouTube, Discord, Roblox)**:
  - **WireGuard**: «чистый» протокол практически полностью заблокирован по статическим сигнатурам 148-байтного handshake у операторов «большой четверки» и ШПД; работают лишь модификации с обфускацией (например, AmneziaWG).
  - **Shadowsocks / SS-2022**: неструктурированные потоки без транспортной маскировки быстро выявляются эвристиками и ML-фильтрами.
  - **YouTube и Discord**: остаются под жестким замедлением/блокировкой; **Roblox** регулярно сталкивается с волнами фильтрации и ошибками подключения у мобильных операторов из-за динамических CDN-диапазонов.
  - **Apple и Google**: тотальной постоянной блокировки нет, но сохраняются периодические сбои отдельных сервисов, API и задержки под влиянием фильтрации ТСПУ.
  - *Примечание по источникам*: проект «РосКомСвобода» приостановил активную операционную деятельность ещё осенью 2025 года, поэтому основная техническая аналитика поступает из обсуждений на Habr, `ntc.party`, канала «ЗаТелеком» и профильных ИБ-изданий.
- **Падение эффективного Path MTU (MTU Blackhole)**:
  - Из-за каскадной инкапсуляции у мобильных (GTP) и ШПД-операторов (PPPoE/VLAN) и промежуточного перенаправления трафика на комплексы ТСПУ эффективный Path MTU на проблемных участках опускается до `1280–1360` байт. Пакеты большего размера без корректной фрагментации/PMTU приводят к зависанию соединений сразу после TLS-рукопожатия.

### 2. Аудит `AppSecrets.cs`, `AllowedSniPool` и текущей SNI-стратегии Obxodka
- **Изменение структуры кодовой базы**: файл `src/core/obxodka.Shared/Config/AppSecrets.cs` отсутствует — класс `AppSecrets` перенесён в `src/core/obxodka.Client/Security/AppSecrets.cs` (содержит только `BackupPublicKeyHashes`, маскированный ключ PFX и методы `obx://`-обфускации). Пул подставных доменов `AllowedSniPool` **полностью удалён** в рамках перехода на архитектуру Stealth v7.0.
- **Текущая реализация (`SniEngine` и `ChromiumHello`)**:
  - В `src/core/obxodka.Client/Core/Engine/SniEngine.cs` для прямых подключений (`ObxodkaStream` / прямой `ObxodkaXhttp`) применяется режим **Zero-SNI** (`EffectiveSni = null` без подмены стороннего SNI, порты `443`, `8443`, `2053` с ротацией `TlsBrowserProfile` и сегментацией ClientHello), что исключает детект по несовпадению IP-SNI (Cross-SNI Mismatch).
  - Для облачных маршрутов через Cloudflare Shield (`ObxodkaWebSocket` / `ObxodkaXhttp`) используется **реальный домен зоны/зеркала** из `servers.json` (`BootstrapConfig.Mirrors` с приоритетом альтернативных пулов перед `PrimaryDomain` на `188.114.96.x`).
  - Генератор `src/core/obxodka.Shared/Stealth/ClientHello/ChromiumHello.cs` **не добавляет** расширение ECH, что исключает мгновенный сброс по сигнатуре ECH.
- **Проверка оставшихся открытых доменов в конфигурации**:
  - `src/core/obxodka.Client/Config/MirrorConfig.cs`: `RemoteServersDiscoveryUrls` использует `cdn.jsdelivr.net`, `raw.githubusercontent.com`, `fastly.jsdelivr.net`, `gcore.jsdelivr.net` — на узлах Fastly, GitHub и Cloudflare периодически возникают коллатеральные сбросы TLS со стороны ТСПУ.
  - `src/core/obxodka.Client/Config/DiagnosticEndpoints.cs`: `PingEndpoints` содержит `https://www.google.com/generate_204`, а `SpeedTestDownloadCandidates` — `https://proof.ovh.net/files/100Mb.dat` (OVH и Google подвержены фильтрации/троттлингу ТСПУ).
- **Рекомендации по доменам (если потребуется внешний пул или диагностические зеркала)**:
  - **Исключить / не использовать для SNI**: любые домены `*.apple.com`, `dl.google.com`, `gitlab.com`, `epicgames.com`, `cloudflare-ech.com`, а также любой сторонний SNI поверх IP зарубежных VPS (мгновенный Cross-SNI бан).
  - **Надёжная стратегия**: сохранять **Zero-SNI** для прямого Origin IP и собственные валидные домены на альтернативных Edge-пулах. Для диагностических/bootstrap-запросов в РФ опираться на устойчивые внутрироссийские узлы (`ya.ru`, `77.88.8.8`, `speedtest.selectel.ru`, `mirror.yandex.ru`, либо нейтральные ресурсы вроде `vk.com` / `ozon.ru` для проверки доступности сети) и резервный discovery-эндпоинт вне контура Fastly/Cloudflare.

### 3. Конкретные действия для кодовой базы Obxodka
1. **Включить Early-Stage 16 КБ паддинг во всех транспортах**: в `src/core/obxodka.Client/Core/Transports/Stream/ObxodkaStreamTransport.Duplex.cs` используется `ObxodkaFraming.EarlyStageWindowBytes` (`isEarly = true` для первых 16 384 байт), однако в `src/core/obxodka.Client/Core/Transports/WebSocket/ObxodkaWebSocketTransport.Pumps.cs` (строка 226) и `src/core/obxodka.Client/Core/Transports/Xhttp/ObxodkaXhttpTransport.cs` (строка 719) метод `ObxodkaFraming.CalculatePaddingLength` вызывается без флага `isEarlySession`. Передать учёт стартового окна 16 КБ в WS и XHTTP транспорты против ML-анализа первых пакетов.
2. **Убрать фиксированный 5-секундный ритм heartbeat в XHTTP**: в `ObxodkaXhttpTransport.PingLoopAsync` (строка 805) используется строгий `Task.Delay(5000, ct)`. Добавить случайный джиттер интервала (например, 4200–7200 мс), чтобы исключить периодическую сигнатуру для ML-классификатора АСБИ.
3. **Снизить стартовый `InitialMtu` для прямого транспорта**: в `src/core/obxodka.Shared/MtuEngine/SmartMtuEngine.cs` задано `InitialMtu = 1420`, а `OctopusEngine.MtuWatchdog.ScheduleSmartMtuScan(4000)` запускает замер лишь через 4 секунды после старта (в то время как WS/XHTTP сразу фиксируются на `DefaultMtu = 1280`). На деградировавших мобильных сетях с Path MTU ~1280–1340B целесообразно понизить стартовый `InitialMtu` до `1340–1360` или запускать быструю эскалацию от `1280` вверх, избегая 4-секундного MTU blackhole.
4. **Очистить/дополнить внешние URL в `MirrorConfig` и `DiagnosticEndpoints`**: убрать или понизить приоритет `proof.ovh.net` и `www.google.com/generate_204` в `src/core/obxodka.Client/Config/DiagnosticEndpoints.cs` и предусмотреть в `src/core/obxodka.Client/Config/MirrorConfig.cs` резервный discovery-URL вне Fastly/GitHub/Cloudflare.

---

## [30.10.2026 16:50 UTC+5] — Анализ за последние 24-48 часов: Законопроект об ограничении зарубежного трафика, сбои L7-эвристик ТСПУ (npm/GitLab), подавление Cloudflare ECH и Active Probing

### 1. Выявленные сетевые инциденты и действия РКН/ТСПУ (28-30 октября 2026)
- **Законодательная инициатива по тотальному контролю и квотированию зарубежного трафика**:
  - Минцифры РФ и регуляторы подготовили поправки к отраслевому закону о связи: предлагается обязать операторов пропускать **100% трафика к зарубежным доменам через ТСПУ** с наделением ведомства правом принудительного ограничения (квотирования) объема международного трафика для абонентов.
  - В проект трехлетнего бюджета (2027–2029 гг.) заложено свыше **60 млрд рублей** на модернизацию и расширение аппаратных мощностей ТСПУ для обеспечения глубокой фильтрации возрастающих объемов шифрованного трафика.
- **Массовые сбои L7-фильтрации ТСПУ и ложноположительные дропы (утро 30 октября)**:
  - В интервале 10:00–12:00 МСК на сетях магистральных провайдеров зафиксирован резкий всплеск сбросов `TCP RST` и таймаутов на этапе TLS Handshake при обращениях к легитимным зарубежным IT-инфраструктурам: `registry.npmjs.org`, узлам `GitLab`, `Docker Hub` и CDN Fastly.
  - Причина — очередной цикл централизованного накатывания обновлений эвристических фильтров ЦМУ ССОП без предварительного изолированного канареечного тестирования.
- **Региональные ограничения мобильного интернета и «белые списки»**:
  - В Москве (зона ТТК) и Санкт-Петербурге с 27 по 29 октября вводились плановые подавления мобильной передачи данных в рамках протоколов безопасности массовых мероприятий (функционировали только ШПД, Wi-Fi и ограниченный белый список госсервисов).
  - В ночь с 29 на 30 октября в ряде секторов Московского региона и возле аэропортов (Шереметьево, Домодедово, Внуково, Жуковский) фиксировались экстренные локальные отключения и деградация мобильного LTE-трафика из-за мер противодействия БПЛА.
- **Блокировка Cloudflare ECH (Encrypted Client Hello) и административное давление**:
  - ТСПУ продолжает жесткую фильтрацию TLS ClientHello с расширением ECH (`Outer SNI` заглушки): соединения сбрасываются по таймауту либо через RST. РКН выпустил официальные предписания российским владельцам ресурсов с требованием принудительного отключения TLS ECH на стороне CDN Cloudflare.
- **Ужесточение поведенческого анализа (Early-Stage 16KB) и охота на Reality / Shadowsocks**:
  - Полностью зашифрованные неструктурированные потоки без валидной структуры TLS (Shadowsocks-2022) на портах 443/8443 блокируются алгоритмически на уровне ТСПУ через 3–5 пакетов.
  - Для VLESS+Reality усилено применение **Active Probing** и сопоставления IP-SNI (Cross-SNI Discrepancy): если SNI указывает на популярный легитимный ресурс (Microsoft, Apple, Cloudflare), а IP-адрес принадлежит ASN типичных зарубежных VPS (Vultr, Hetzner, DigitalOcean), сканеры ЦМУ ССОП производят проверочный зондаж и глушат связку IP:порт.
- **Подавление нестандартного UDP и HTTP/3 (QUIC)**:
  - Мобильные операторы продолжают принудительно дропать UDP 443 к зарубежным хостам, вынуждая браузеры и приложения откатываться на TCP, где активен L7-анализ заголовков SNI. Сохраняется тотальная блокировка WireGuard (хендшейки 148 байт).

### 2. Оценка устойчивости и статус протокола Obxodka (Octopus Stealth v7)
- **Early-Stage 16KB Traffic Morphing**:
  - Механизм `EarlyStageWindowBytes = 16384` (рандомизация длин фреймов и подмешивание 120..520 байт паддинга для пакетов < 240B) успешно нивелирует поведенческие детекторы ТСПУ, имитируя распределение длин типичной браузерной телеметрии.
- **Архитектура Anycast CDN-Shield и Worker Relay**:
  - Маршрутизация трафика через Cloudflare Edge WSS (`104.21.x.x`) с легитимным доменом полностью устраняет уязвимость перед Cross-SNI проверками и Active Probing хостинговых IP.
  - Наличие резервного Poland Worker Relay (`70.34.246.53`) обеспечивает устойчивость API при локальных блокировках прямых адресов Master-ноды.
- **Фиксация TCP MSS (Golden Baseline 1140B)**:
  - Предотвращает образование Downlink Blackhole при снижении Path MTU у мобильных операторов в условиях каскадной ТСПУ-фильтрации.

## [25.10.2026 12:00 UTC+5] — Анализ за последние 24-48 часов: Cross-SNI Spoofing Detection, эвристика первых 16 КБ, MTU-Blackhole и блокировка Anycast/ECH

### 1. Выявленные сетевые инциденты и действия ТСПУ (23-25 октября 2026)
- **Ужесточение Cross-SNI Spoofing Detection (IP-SNI Mismatch)**:
  - ТСПУ на сетях магистральных и ШПД-провайдеров (Ростелеком, АКАДО, Дом.ру, МТС) активировали строгую перекрестную проверку SNI и ASN/IP назначения.
  - Попытки отправки легитимного SNI (`dl.google.com`, `login.microsoftonline.com`, `login.live.com`) напрямую на IP зарубежных VPS (Vultr AS20473, Hetzner AS24940, DigitalOcean AS14061) мгновенно детектируются: ТСПУ глушит обратный канал данных к клиенту (симптом **`TX > 0, RX = 0` / Downlink Freeze**) либо инжектирует фиктивный пакет `TCP RST`.
- **Поведенческая эвристика на отрезке первых 16 КБ трафика (Early-Stage Session Inspection)**:
  - ТСПУ перешел от статичной сигнатурной фильтрации к поточному анализу энтропии, распределения длин пакетов и таймингов на старте сессии.
  - Полностью зашифрованные неструктурированные потоки без валидной структуры TLS (голый Shadowsocks-2022, сырые VMess-пакеты) на портах 443/8443 блокируются через 3–5 пакетов после рукопожатия.
  - Активизировано активное зондирование (Active Probing): специализированные сканеры ЦМУ ССОП направляют повторные хендшейки на IP серверов, генерирующих подозрительный трафик.
- **Тотальное подавление Cloudflare ECH и троттлинг диапазонов Cloudflare**:
  - Полная блокировка `ClientHello` с расширением Encrypted Client Hello (`cloudflare-ech.com`). Соединения сбрасываются по таймауту.
  - Периодический троттлинг и дроп пакетов в подсетях Anycast Cloudflare (`104.16.0.0/12`, `172.64.0.0/13`) у мобильных операторов «Большой четверки».
- **Снижение Path MTU и Downlink Blackhole (MSS Clamping Issue)**:
  - Вследствие каскадной инкапсуляции (GTP у сотовых операторов, PPPoE/VLAN у ШПД и аппаратные перехватчики ТСПУ) эффективный Path MTU снизился до 1280–1340 байт.
  - Пакеты с флагом `DF=1` (Don't Fragment) размером более 1340 байт молча уничтожаются ТСПУ без отправки `ICMP Type 3 Code 4 (Fragmentation Needed)`. Это приводит к «залипанию» сессии сразу после успешного TLS-хендшейка при передаче первого крупного блока данных.
- **Блокировка UDP-протоколов и сервисов**:
  - Сохраняется блокировка WireGuard (хендшейк-пакеты 148 байт с типом сообщения 1 дропаются на пограничных узлах).
  - Жесткая блокировка Discord: сброс голосового RTC UDP-трафика (порты 50001–50050) и блокировка API-эндпоинтов.
  - YouTube: дроп UDP-трафика HTTP/3 (QUIC порт 443) и принудительное замедление потоков GGC кэшей на территории РФ.

### 2. Действия и рекомендации для Obxodka
- **Переход на архитектуру Anycast CDN-Shield (Cloudflare WSS)**:
  - Прямое подключение к IP зарубежных хостингов (Vultr) с поддельным SNI больше нежизнеспособно.
  - Реализован дуплексный WebSocket-туннель через Cloudflare Edge (104.21.x.x) с валидным доменом и 100% совпадением SNI, что полностью защищает от детекции Cross-SNI и скрывает реальный IP ноды.
- **Строгий золотой стандарт зажима MSS (Golden MSS Baseline)**:
  - Фиксация внутреннего TCP MSS на уровне строго `1140 байт` (IPv4) и `1120 байт` (IPv6) для MTU 1280.
  - Полный инкапсулированный фрейм Obxodka (Header + TLS 1.3 tag + Outer TCP/IP) составляет 1262 байта, что гарантированно укладывается в минимальный MTU 1280 байт и предотвращает дропы ТСПУ.
  - Задействованы правила ядра Linux iptables (`PREROUTING`, `FORWARD`, `POSTROUTING --set-mss 1140`) и `advmss 1140` в маршрутах по умолчанию.
- **Двухстадийная фрагментация TLS ClientHello (TCP Segmentation)**:
  - Нарезка пакета ClientHello на 2 сегмента непосредственно в клиенте для ослепления DPI-парсеров ТСПУ, ожидающих целостный заголовок в первом TCP-пакете.

---

## [22.10.2026 10:00 UTC+5] — Массовая фильтрация сервисов Apple ТСПУ, блокировка Cloudflare ECH и сигнатурный анализ WireGuard

### 1. Выявленные сетевые инциденты и действия ТСПУ
- **Фильтрация и RST-сбросы доменов Apple**: ТСПУ на магистральных узлах РФ активно фильтрует TLS-хендшейки к сервисам Apple (`weather-data.apple.com`, `gateway.icloud.com`, `configuration.apple.com`). Соединения сбрасываются через TCP Reset либо искусственно подвешиваются по таймауту. В логах клиентов это приводило к сбоям `TaskCanceledException` при использовании Apple-доменов в пуле стелс-маскировки SNI.
- **Блокировка Cloudflare ECH (Encrypted Client Hello)**: ТСПУ определяет и дропает `ClientHello` пакеты с расширением ECH (`cloudflare-ech.com`), что делает невозможным прямой доступ к ресурсам за Cloudflare с включенным ECH.
- **Сигнатурная фильтрация WireGuard**: ТСПУ детектирует и блокирует первые пакеты хендшейка WireGuard (статические заголовки и размеры UDP-пакетов).
- **Сетевой MTU у мобильных операторов**: У большинства мобильных операторов РФ и части ШПД-провайдеров реальный Path MTU снижен до 1280–1360 байт (из-за наслоения туннелей GTP/PPPoE/ТСПУ). Пакеты 1400–1500 байт с флагом DF дропаются.

### 2. Действия и рекомендации для Obxodka
- **Удалены домены Apple из AllowedSniPool**: `weather-data.apple.com`, `gateway.icloud.com` и `configuration.apple.com` заменены на устойчивые домены Microsoft (`login.microsoftonline.com`, `teams.microsoft.com`, `c.s-microsoft.com`).
- **Внедрен серверный SmartMtuEngine**: На сервере активирован динамический расчет MTU для каждого клиента, двустороннее зажимание TCP MSS в коде C# и автоматическая фрагментация IPv4 для игрового трафика (Roblox, UDP).
- **Изоляция стелс-протокола**: Трафик Obxodka маскируется под HTTP/2 duplex POST с 2-стадийной сегментацией TLS ClientHello, что успешно обходит DPI и сигнатурный анализ.
