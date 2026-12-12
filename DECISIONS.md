# Decisions

এই ফাইলটিতে assignment brief-এ সরাসরি বলা না থাকা বিষয়গুলো কীভাবে
সমাধান করেছি, তার সংক্ষিপ্ত ব্যাখ্যা রাখা হলো।

## Database setup and migrations

EF Core migrations repository-তে রাখা হয়েছে এবং API startup-এ pending
migration স্বয়ংক্রিয়ভাবে চালানো হয়। ফলে নতুন কেউ repository clone করে
প্রথমবার API চালালে table, constraint এবং index নিজে তৈরি হবে; পরের
release-এ নতুন migration থাকলে সেটিও apply হবে।

Migration দিয়ে PostgreSQL server-এর ভেতরে target database তৈরি করার চেষ্টা
করিনি। Database তৈরি করা server-level কাজ এবং সাধারণ application user-এর
সেই permission থাকা উচিত নয়। তাই README-তে একবার empty database তৈরির
নির্দেশনা আছে; এরপর schema-এর পুরো lifecycle migration সামলায়। `EnsureCreated`
ব্যবহার করিনি, কারণ সেটি migration history এড়িয়ে যায়।

## Branch selection

নতুন browser বা invalid পুরোনো selection-এর ক্ষেত্রে প্রথম branch-কে
স্বয়ংক্রিয়ভাবে বেছে নিইনি। Topbar-এর default হলো `All Branches`। এতে user
চুপিচুপি ভুল branch-এর data বা payment context-এ চলে যায় না। Dashboard এবং
read-only list-এ empty selection মানে সব branch; কিন্তু payment collection
এবং daily collection report-এর মতো branch-specific কাজের জন্য user-কে
স্পষ্টভাবে branch বেছে নিতে হয়।

## Admission and branch-program model

একটি program একাধিক branch-এ চালানো যেতে পারে, তাই program-এর সঙ্গে
branch-এর সম্পর্ক আলাদা `BranchProgram` entity-তে রাখা হয়েছে। Seat capacity
এবং active/inactive status-ও এই assignment-এর বৈশিষ্ট্য, program-এর
global বৈশিষ্ট্য নয়।

## Fee history and snapshots

Course fee পরিবর্তন করলে পুরোনো admission-এর হিসাব বদলানো যাবে না। তাই fee
append-only history-তে রাখা হয়েছে এবং admission তৈরির সময় fee, discount এবং
payable-এর snapshot সংরক্ষণ করা হয়েছে।

## Money and rounding

টাকার সব amount integer Taka হিসেবে সংরক্ষণ করা হয়েছে। Discount course-wise
হিসাব করে `.5` হলে উপরের পূর্ণটাকায় round করা হয়েছে। এতে floating-point
precision-এর ঝুঁকি থাকে না।

## Payment integrity

Payment delete বা edit করা যায় না; ভুল হলে আলাদা reversal record তৈরি হয়।
একটি payment-এর জন্য unique reversal constraint আছে। Due হিসাব হয় posted
payment থেকে reversal ও refund বাদ দিয়ে।

একই admission-এর payment ও reversal একসঙ্গে চললে race condition এড়াতে
PostgreSQL transaction-scoped advisory lock ব্যবহার করেছি। Receipt counter-ও
একই transaction-এর মধ্যে atomically increment হয়। Optional idempotency key
network retry বা দ্রুত double-click-এ duplicate payment আটকায়।

## Receipt number

Receipt হলো collection branch code-এর তিন digit এবং branch-scoped সাত digit
serial মিলিয়ে দশ digit। Serial date অনুযায়ী reset হয় না; failed transaction
commit না হলে serial gap হয় না। Payment code receipt থেকে immutableভাবে
তৈরি হয়।

## Business timezone

Database timestamp UTC-তে সংরক্ষণ করা হলেও collection report, code serial এবং
সব business date Asia/Dhaka অনুযায়ী নির্ধারিত। Server অন্য timezone-এ চললেও
ফল একই রাখার জন্য এই আলাদা business-time helper ব্যবহার করা হয়েছে।
Student, program এবং course code-এর daily prefix-ও একই business date helper
দিয়ে তৈরি হয়; server-এর local timezone তারিখের উপর প্রভাব ফেলে না।

## Collection cache

Redis-এ শুধু short-lived collection report cache রাখা হয়েছে। PostgreSQL
authoritative source হিসেবে থাকে। Payment create বা reversal-এর পর সংশ্লিষ্ট
branch/date cache invalidate করা হয়। Redis unavailable হলে in-memory fallback
থাকে, যাতে financial operation cache-এর উপর নির্ভর না করে।

## Pagination and frontend loading

API page size সর্বোচ্চ 100 রাখা হয়েছে। Payment history-এর সব page এনে UI
client-side search, sorting এবং export করতে পারে। বড় production dataset হলে
server-side filtering ও export job যোগ করা উচিত।

## Deferred production concerns

Assignment-এ login না থাকায় এই version-এ authentication যোগ করা হয়নি।
Production system-এ cashier/admin role, branch-level authorization, audit
actor identity, rate limiting এবং secret manager যোগ করতে হবে। Financial
operation চালানোর আগে backup, monitoring এবং alerting-ও প্রয়োজন।

## API route choices

Assignment-এর payment example student-scoped হলেও একটি student-এর একাধিক
admission থাকতে পারে। তাই payment create endpoint-টি admission-scoped রাখা
হয়েছে:
`/api/admissions/{admissionId}/payments`। এতে payment ভুল admission-এর
হিসাবের সঙ্গে যুক্ত হওয়ার সুযোগ থাকে না। Assignment-এর course update shape
সমর্থনের জন্য `PATCH /api/courses/{id}` alias-ও রাখা হয়েছে; existing UI-এর
`PUT` endpoint একই service ব্যবহার করে।
