# دليل النشر على Render، خطوة بخطوة

الملف ده بيغطي الجزء بتاع Render بس: من أكونت جديد لحد ما الـ API والفرونت يشتغلوا
على النت، ومعاهم testing و staging و production و rollback. الكود نفسه وشرح
القرارات المعمارية موجودين في `README.md` بالإنجليزي.

الوقت المتوقع: من 60 لـ 75 دقيقة، معظمها استنى build.

---

## الفكرة في 5 سطور

عندنا حاجتين مختلفتين تماماً:

1. **الـ API** (`.NET`): ده برنامج شغال 24 ساعة، لازم يبقى جوه **Docker container**
   على Render. Render مش بيشغّل `.NET` على طول، فبنبعتله الـ `Dockerfile` وهو
   يبني منه image ويشغّله.
2. **الفرونت** (Angular): ده مجرد ملفات HTML/JS/CSS. مفيش سيرفر، ومفيش عملية
   شغالة. Render بيحطها على CDN (سيرفرات توزيع سريعة) وبيسميها **Static Site**.

يعني هنعمل **6 خدمات** على Render: API للـ testing، فرونت للـ testing، API
للـ staging، فرونت للـ staging، API للـ production، فرونت للـ production. الستة
على الخطة المجانية، ومفيش كارت بنك في أي خطوة.

والنشر مش هتعمله بإيدك كل مرة. GitHub Actions هو اللي هيقول لـ Render "انشر
الكوميت ده" عن طريق رابط سري اسمه **Deploy Hook**. إحنا بس بنظبط الروابط دي مرة
واحدة، وكل بيئة ليها رابطين: واحد للـ API وواحد للفرونت.

---

## ليه 3 بيئات؟ (testing و staging و production)

خد فكرة سريعة عن الفرق بينهم، لأن ده اللي هيخلي الخطوات الجاية مفهومة:

| البيئة | الكود بيوصلها إمتى | مين بيوافق |
| --- | --- | --- |
| **testing** | أول ما تعمل merge على فرع `develop` | محدش، أوتوماتيك |
| **staging** | أول ما تعمل merge على فرع `main` | محدش، أوتوماتيك |
| **production** | لما تعمل tag زي `v1.0.0` | إنت، من GitHub |

يعني `develop` بيبقى "الشغل الجديد"، و`main` بيبقى "اللي اتجرب في testing"، والـ
tag معناه "ده اللي هيطلع للناس". والـ pull request نفسه بيتبني ويتجرب ومش بينشر
حاجة، أي فرع كان رايح عليه.

**وليه testing أصلاً؟** عشان تبقى فيه بيئة واحدة تجاوب سؤال واحد قبل ما staging
تشيل الشغل: "الفرع اللي اتعمل له merge شغال فعلاً كـ deploy؟" الكود في testing
بيشتغل بنفس الشكل اللي هيطلع بيه بالظبط: نفس الـ Dockerfile، نفس build الفرونت،
نفس الـ deploy hook، ونفس فحص `/version`، وعلى لينك حقيقي تقدر تفتحه بإيدك.
وبكده staging تفضل "بروفة" للـ production، مش طابور merges محدش بص عليها.

**اللي مكانه في testing:** آخر نسخة من `develop`، والمنتج كله شغال، وقاعدة بيانات
فاضية، والفحوصات السريعة بعد كل deploy (اعمل room، اعمل booking، وجرب تحجز نفس
الوقت وتشوف رسالة التعارض). **واللي مش مكانه:** أي بيانات محتاجة تفضل موجودة،
ولا نسخة تانية من إعدادات production، ولا ديمو هتوريه لحد. البيئة دي مؤقتة
بطبعها، وملف SQLite بيتمسح مع كل deploy زي أي خدمة مجانية على Render.

---

## قبل ما تبدأ، تأكد من 3 حاجات

1. عندك أكونت GitHub، والكود الجديد ده اترفع على الريبو **على فرع `main`**،
   وعندك كمان فرع **`develop`** (هتعمله في الخطوة 1 لو مش موجود).
   (Render بيقرأ `render.yaml` من الفرع اللي هتختاره، والـ pipeline بيشتغل على
   `main` و `develop`.)
2. الـ zip اتفك على جهازك، وفيه فولدر `web` وفولدر `src` وملف `render.yaml`.
3. عندك متصفح ووقت. أول build بياخد من 5 لـ 10 دقايق، وده طبيعي.

> **لو ظهرت في أي شاشة خانة بتطلب كارت بنك أو بطاقة، متكملش، ابعتلي سكرين شوت.**
> الخطة المجانية مش محتاجة كارت، وأي شاشة بتطلبه غالباً بتكون خدمة مدفوعة
> اخترناها بالغلط.

---

## الخطوة 1: ارفع النسخة الجديدة على GitHub

لو الكود لسه على جهازك، من جوه فولدر المشروع:

```bash
git checkout main
git add .
git commit -m "Clean Architecture + Angular client + Render blueprint"
git push origin main
```

**إيه اللي بيحصل:** Render مش بيقرأ من جهازك، بيقرأ من GitHub. فلو الريبو مش
متحدّث، Render هيعمل build لنسخة قديمة ومش هتلاقي `render.yaml` أصلاً.

وبعد ما ترفع، اعمل فرع `develop` لو مش موجود، لأن ده اللي بينشر على testing:

```bash
git checkout -b develop
git push origin develop
```

---

## الخطوة 2: أكونت Render

1. افتح `render.com`.
2. دوس **Get Started** (أو **Sign Up**).
3. اختار **GitHub** (مش إيميل). ده أسهل طريق لأن Render محتاج يشوف الريبو بتاعك.
4. GitHub هيسألك **Authorize Render**. دوس **Authorize**.
5. لو سألك تختار الريبوهات: اختار **Only select repositories** وحدد ريبو
   `room-booking-api`، أو **All repositories** لو مش فارقة معاك.
6. هتوصل لصفحة اسمها **Dashboard** فيها قائمة الخدمات (فاضية دلوقتي) وزرار
   **New +** فوق على اليمين.

**إيه اللي بيحصل:** Render بقى عنده صلاحية *قراءة* الكود بس. مفيش صلاحية كتابة،
ومش هيعدّل في ريبو ولا في حساب GitHub بتاعك.

---

## الخطوة 3: اعمل الـ Blueprint (الخدمات الستة مرة واحدة)

في ملف `render.yaml` إحنا كاتبين الخدمات الستة وإعداداتها. Render بيقرأ الملف
ده ويعملهم كلهم في خطوة واحدة، بدل ما تعمل 6 خدمات بإيدك وتغلط في إعداد.

1. من الـ Dashboard دوس **New +** (فوق على اليمين).
2. اختار **Blueprint**.
3. هتلاقي قائمة بالريبوهات، اختار `room-booking-api`.
4. لو مش لاقي الريبو: دوس **Configure account** وامنح Render صلاحية الوصول للريبو،
   وبعدين ارجع.
5. حدد الفرع **main**، واسم الـ Blueprint سيبه زي ما هو.
6. هتشوف شاشة فيها الستة خدمات وأسماؤهم:
   - `roombooking-api-testing`
   - `roombooking-web-testing`
   - `roombooking-api-staging`
   - `roombooking-web-staging`
   - `roombooking-api-production`
   - `roombooking-web-production`
7. دوس الزر الأخضر اللي تحت (**Apply**).

**إيه اللي بيحصل دلوقتي:** Render بيبدأ يعمل أول deploy لكل خدمة، وده بياخد من 5
لـ 10 دقايق. هتلاقي قدام كل خدمة علامة صفراء (In progress) وبعدها خضراء (Live).

**إيه اللي هتشوفه لما تخلص:** 6 خدمات، كل واحدة ليها لينك زي:

```
https://roombooking-api-testing.onrender.com
https://roombooking-web-testing.onrender.com
https://roombooking-api-staging.onrender.com
https://roombooking-web-staging.onrender.com
https://roombooking-api-production.onrender.com
https://roombooking-web-production.onrender.com
```

> **مهم:** لو Render قال إن اسم خدمة محجوز، هيضيف عليه حروف، فاللينك هيبقى مختلف.
> في الحالة دي افتح `.github/workflows/pipeline.yml` و`.github/workflows/rollback.yml`
> وغيّر الـ 6 روابط في جزء `env:` في كل واحد فيهم للأسماء الحقيقية.

**جرّب بنفسك دلوقتي:** افتح لينك الـ API بتاع testing وزوّد عليه `/health`:

```
https://roombooking-api-testing.onrender.com/health
```

لازم تشوف `{"status":"ok"}`. وافتح لينك فرونت testing، لازم تلاقي الصفحة بتاعة Room
Booking وشغالة. لو الصفحة فتحت ولسه بتقول "No rooms yet"، ده طبيعي، قاعدة
البيانات جديدة وفاضية.

---

## الخطوة 4: هات الـ 6 Deploy Hooks

الـ **Deploy Hook** هو لينك سري، لما تبعته request بيقول لـ Render "انشر الخدمة
دي من الكوميت الفلاني". ده اللي GitHub Actions هيستخدمه.

هتكرر نفس الخطوات 6 مرات، مرة لكل خدمة (testing و staging و production،
وكل واحدة ليها API وفرونت):

1. من الـ Dashboard، دوس على اسم الخدمة.
2. من القائمة الشمال اختار **Settings**.
3. انزل لتحت لحد قسم **Deploy Hook**.
4. دوس **Copy** (أو حدد اللينك وانسخه).
5. الصقه في ملف مؤقت عندك (Notepad مثلاً) مع اسم الخدمة جنبه.

اللينك شكله كده:

```
https://api.render.com/deploy/srv-xxxxxxxxxxxxx?key=yyyyyyyyyyyy
```

**إيه اللي بيحصل:** الرابط ده مفتاح. أي حد معاه يقدر ينشر. ممنوع تحطه في الكود
أو في الشات أو في سكرين شوت. مكانه الصح هو **GitHub Secrets** في الخطوة الجاية.

---

## الخطوة 5: حط الـ Hooks في GitHub Secrets

1. افتح الريبو على GitHub.
2. **Settings** (تاب في الريبو، مش في حسابك).
3. من القائمة الشمال: **Secrets and variables** ثم **Actions**.
4. دوس **New repository secret** وأضف الستة دول، واحد واحد:

| الاسم بالظبط | القيمة |
| --- | --- |
| `RENDER_TESTING_API_HOOK` | لينك Deploy Hook بتاع `roombooking-api-testing` |
| `RENDER_TESTING_WEB_HOOK` | لينك Deploy Hook بتاع `roombooking-web-testing` |
| `RENDER_STAGING_API_HOOK` | لينك Deploy Hook بتاع `roombooking-api-staging` |
| `RENDER_STAGING_WEB_HOOK` | لينك Deploy Hook بتاع `roombooking-web-staging` |
| `RENDER_PROD_API_HOOK` | لينك Deploy Hook بتاع `roombooking-api-production` |
| `RENDER_PROD_WEB_HOOK` | لينك Deploy Hook بتاع `roombooking-web-production` |

> الأسماء لازم تكون حرف بحرف زي الجدول. لو غلطت في حرف، الـ pipeline هيفشل ويقولك
> `secret not found`.

**إيه الفرق بين Secret و Variable؟** الاتنين قيم بتتحط في GitHub، لكن الـ
**Secret** بيتشفر ومحدش يقدر يقراه بعد ما تحفظه (بيستخدم للمفاتيح واللينكات
السرية). الـ **Variable** عادي وبيتقرأ (بيستخدم لأسماء وإعدادات مش سرية). عشان
كده الـ hooks سر، واللي بعده variable.

---

## الخطوة 6: فعّل النشر

1. نفس الشاشة: **Settings** → **Secrets and variables** → **Actions**.
2. دوس تاب **Variables** (جنب Secrets).
3. دوس **New repository variable**.
4. الاسم: `RENDER_DEPLOY_ENABLED` والقيمة: `true`.

**إيه اللي بيحصل:** ملف الـ pipeline فيه شرط: لو المتغير ده مش موجود أو مش
`true`، خطوات النشر بتتخطى (skipped) والـ build والاختبارات بتشتغل عادي. ده مقصود:
قبل ما تظبط Render، الـ pipeline مش هيفشل بسبب secrets ناقصة. أول ما تحط `true`،
النشر بيتفعّل.

---

## الخطوة 7: اعمل بيئة production وبوابة موافقة

عشان production ميتنشرش لوحده، محتاج توقف وتوافق بإيدك.

1. في الريبو على GitHub: **Settings** → **Environments**.
2. دوس **New environment**، الاسم بالظبط: `production`.
3. دوس **Configure environment**.
4. فعّل **Required reviewers**.
5. دوس **Add required reviewers** واختار **نفسك** (اسم حسابك).
6. دوس **Save protection rules**.

**إيه اللي بيحصل:** أي job في الـ workflow مربوط بالـ environment ده هيقف ويستنى
حد يوافق. ده اللي بيخلي "production" كلمة ليها معنى: مفيش كود بيوصل للمستخدمين
من غير خطوة بشرية.

> اعمل environment تاني اسمه `staging` وتالت اسمه `testing` بنفس الطريقة، بس
> **من غير** required reviewers. لو مش موجودين، GitHub بيعملهم تلقائي أول مرة
> والنشر فيهم بيشتغل لوحده، وده اللي إحنا عايزينه.

---

## الخطوة 8: أول نشر (testing من develop، وبعدها staging من main)

1. في الريبو، افتح تاب **Actions**.
2. اعمل push على `develop` (أو merge pull request عليه).
3. دوس على الـ run اللي بدأ.
4. هتلاقي 4 jobs: **Build and test**، **Deploy testing**، **Deploy staging**،
   **Deploy production**.

**إيه اللي بيحصل جوه كل واحد:**

- **Build and test**: يقرأ الكود، يبني الـ 4 مشاريع، يشغّل 32 اختبار، يبني
  Angular. لو أي حاجة فيهم فشلت، الـ run بيقف هنا ومفيش نشر خالص.
- **Deploy testing**: بيشتغل لما الـ push يبقى على `develop`. بيبعت request للـ
  deploy hook بتاع API testing، ونفس الحاجة لفرونت testing، وبعدين **يستنى**.
  مش بيكتفي إن Render قال "بدأت"، لأ بيسأل
  `https://roombooking-api-testing.onrender.com/version` لحد ما الرد يقول إن
  الكوميت اللي اتنشر هو نفسه اللي اتبنى. نفس الفكرة للفرونت بس من `version.json`.
- **Deploy staging**: بيتخطى هنا، لأن ده مش push على `main`.
- **Deploy production**: بيتخطى كمان، لأن ده push عادي مش tag.

**علامة النجاح:** **Build and test** و **Deploy testing** خضراء، والاتنين التانيين
مكتوب عليهم skipped.

**إزاي تتأكد بإيدك:** افتح لينك فرونت testing، اعمل room، واعمل booking، وجرب تعمل
booking تاني في نفس الوقت. لازم تشوف رسالة حمراء بتقول إن الوقت محجوز. لو شوفت
كده، يبقى الفرونت بيكلم الـ API فعلاً على النت، ومش على localhost.

**وبعدها staging:** اعمل pull request من `develop` لـ `main` واعمله merge. هتلاقي
run جديد، المرة دي **Deploy staging** هو اللي بيشتغل و**Deploy testing** بيتخطى.
افتح لينك فرونت staging وجرب نفس الفحوصات.

---

## الخطوة 9: production

production بيتنشر بـ tag، مش بكل push. ده معناه إنك بتقرر إمتى الكود يطلع للناس.
وقبل الـ tag، المفروض الكوميت يكون عدّى على staging (merge على `main`).

```bash
git tag v1.0.0
git push origin v1.0.0
```

1. افتح **Actions**، هتلاقي run جديد بدأ بسبب الـ tag.
2. بعد ما **Build and test** ينجح، هتلاقي **Deploy production** واقف ومكتوب
   **Waiting** أو **Review pending**.
3. دوس على الـ job، هتلاقي زر **Review deployments**.
4. اختار `production`، واكتب أي ملاحظة (اختياري)، ودوس **Approve and deploy**.

**إيه اللي بيحصل:** نفس خطوات staging بس على خدمات production. والفرق إن حد
(إنت) قال "موافق" قبلها.

---

## الخطوة 10: rollback (لو حصلت مشكلة)

1. **Actions** → من القائمة الشمال اختار **rollback**.
2. **Run workflow**.
3. `environment`: اختار `testing` أو `staging` أو `production`.
4. `commit_sha`: الكوميت اللي عايز ترجع له (40 حرف، من صفحة commits في GitHub أو
   من `git log`).
5. **Run workflow**. لو production، هتستنى موافقتك زي المرة اللي فاتت.

**إيه اللي بيحصل:** Render بيرجع ينشر نفس الكوميت القديم (هو عنده الـ image
متبني بالفعل)، والـ workflow بيتأكد من `/version` و `version.json` إن الخدمتين
رجعتوا فعلاً. مش بنعمل revert للكود، بنغيّر اللي شغال بس.

---

## حدود الخطة المجانية (اقرأها مرة واحدة)

- **الخدمة بتنام.** لو مفيش زيارات 15 دقيقة، Render بيوقف الخدمة، وأول request
  بعدها بياخد حوالي دقيقة لحد ما تصحى. ده مش عطل، ده طبيعي في المجاني.
- **قاعدة البيانات بتتمسح.** الملف بتاع SQLite بيتبني من جديد مع كل deploy أو
  restart أو صحوة. يعني الـ demo بيرجع فاضي. البيانات الحقيقية محتاجة قاعدة بيانات
  مُدارة (مدفوعة، أو Postgres مجاني بيخلص بعد 30 يوم).
- **750 ساعة في الشهر** لكل workspace، بتتشارك بين كل الخدمات المجانية. عندك
  3 خدمات API، بس بيستهلكوا وقت وهم صاحيين بس (لو فضلوا صاحيين الشهر كله
  كانوا هياخدوا حوالي 2190 ساعة). لو Render وقف خدماتك المجانية في
  آخر الشهر، ده السبب، وبيرجع أول الشهر الجاي.
- **الفرونت مش بيستهلك ساعات**، هو CDN.

---

## لو حصلت مشكلة

| اللي شايفه | السبب غالباً | الحل |
| --- | --- | --- |
| صفحة الفرونت فتحت بس مفيش بيانات وخنقة حمراء | الفرونت بيحاول يكلم API غلط، أو الـ API نايم | افتح لينك الـ API لوحده وزوّد `/health`، لو رد يبقى المشكلة في الـ `API_BASE_URL` |
| `Failed to fetch` في console المتصفح | CORS أو لينك API غلط | اللينك الصح موجود في بادج فوق في الصفحة جنب كلمة API، قارنه بلينك الـ API الحقيقي |
| الـ pipeline فشل عند `secret not found` | اسم الـ secret غلط أو ناقص | راجع الأسماء الستة في الخطوة 5 |
| الـ pipeline وقف عند `Gave up waiting` | الـ build لسه شغال على Render، أو الـ URL في الـ workflow مش مطابق | افتح صفحة الخدمة في Render وشوف **Deploys**، وصحح الروابط في `env:` |
| الـ Blueprint فشل وقت الـ Apply | خطأ في `render.yaml` أو اسم خدمة محجوز | الرسالة بتقول الخدمة والسبب، ابعتلي السكرين شوت |
| الفرونت فتح صفحة بيضاء | build الفرونت فشل أو الـ publish path غلط | في Render: الخدمة → **Logs**، شوف آخر build |
| كل حاجة خضراء بس البيانات بتختفي | طبيعي، الـ filesystem مؤقت | شوف قسم حدود الخطة المجانية فوق |

---

## الميكانيكا: إيه اللي بيحصل فعلاً ورا كل خطوة

**الـ Docker image.** Render بيقرأ `Dockerfile`: مرحلة أولى فيها .NET SDK بتبني
الكود، ومرحلة تانية فيها runtime بس، والـ image النهائي مبيحتويش على compiler
خالص. الحجم أصغر، والسطح اللي ممكن يتضرب أصغر.

**ليه بورت 10000.** Render بيوجّه الترافيك للبورت اللي الـ image بيعلن عنه
(`EXPOSE 10000`)، والبرنامج لازم يسمع على `0.0.0.0` مش `localhost`، وإلا Render
مش هيوصله. عشان كده في `Dockerfile` فيه `ASPNETCORE_URLS=http://0.0.0.0:10000`.

**الـ health check.** `healthCheckPath: /health` معناه إن Render بيسأل الـ API
"انت كويس؟" قبل ما يحوّل عليه الترافيك. لو مردش، الـ deploy بيفشل وبيعمل rollback
لوحده للنسخة اللي قبلها.

**الـ static site.** Render بيعمل `npm ci && npm run build` جوه فولدر `web`،
وبياخد الناتج من `dist/roombooking-web/browser`، وبيحطه على CDN. مفيش سيرفر،
ومفيش cold start، ومفيش ساعات بتتستهلك.

**`config.js` و `version.json`.** قبل الـ build، سكريبت
`web/scripts/write-config.mjs` بيكتب ملفين: واحد فيه عنوان الـ API
(`API_BASE_URL`)، والتاني فيه الكوميت (`RENDER_GIT_COMMIT`). عشان كده نفس
الكود بيشتغل على testing وعلى staging وعلى production من غير ما تغيّر حرف.

**الـ deploy hook.** `curl -X POST "https://api.render.com/deploy/srv-xxx?key=yyy&ref=<commit>"`
معناها: "انشر الخدمة دي من الكوميت ده بالظبط". الـ `ref` هي اللي بتخلي النشر
محدد، مش "آخر حاجة على الفرع".

**التحقق بعد النشر.** `/version` بيرجع الكوميت اللي الـ container شغال بيه،
و`version.json` نفس الحاجة للفرونت. الـ pipeline بيقارنهم بالكوميت اللي اتبنى،
وبكده "النشر نجح" مش كلام، ده رقمين متطابقين.

**الـ environments في GitHub.** الـ environment هو اللي بيحوّل الـ job من "شغال
على طول" لـ "واقف مستني موافقة". ولما توافق، الـ secrets الخاصة بالبيئة (لو حطيت)
هي اللي بتتبعت، مش غيرها.

---

## بعد ما تخلص

عندك دلوقتي 3 حاجات تقدر تحكيها في أي انترفيو، وكلها حقيقية:

1. مشروع مقسّم Clean Architecture، وفيه اختبارات للـ use cases من غير سيرفر ولا
   قاعدة بيانات، واختبارات للـ API على HTTP حقيقي.
2. CI/CD فيه بوابات: build واختبارات على كل pull request، testing تلقائي من
   `develop`، staging تلقائي من `main`، production بموافقة، و rollback بكوميت
   محدد لأي بيئة من التلاتة.
3. التحقق بعد النشر: مش بس "الـ pipeline قال تم"، لأ "الخدمة الشغالة بترد بالكوميت
   ده".

الخطوة اللي بعدها في التعلم: شيل `EnsureCreated` وحط EF Core migrations، وبعدها
اقفل ثغرة الـ race في فحص التعارض (موجودة ومكتوبة في `README.md` تحت
"Known gap").
