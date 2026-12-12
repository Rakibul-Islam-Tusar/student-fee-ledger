# AI Usage

এই assignment-এর সময় AI tool-কে implementation assistant এবং review partner
হিসেবে ব্যবহার করেছি। Final decision, validation এবং repository-তে থাকা code
আমি নিজে review করে নিয়েছি।

## কীভাবে ব্যবহার করেছি

প্রথমে assignment brief বুঝে Business Requirements Specification (BRS)
তৈরি করেছি। BRS-এর কয়েকটি version AI-এর সাহায্যে review ও refine করেছি।
তারপর Software Requirements Specification (SRS), Requirement Traceability
Matrix (RTM), process-flow diagram, ERD এবং database schema তৈরি করেছি।

প্রতিটি ধাপে আগের document-এর সঙ্গে পরের document মিলিয়ে inconsistency খুঁজে
সংশোধন করেছি। Architecture design final করার পর backend এবং React frontend
module-by-module তৈরি করতে AI-এর সাহায্য নিয়েছি, তবে generated code সরাসরি
blindly গ্রহণ করিনি।

AI-এর সাহায্যে তৈরি বা review করা অংশগুলোর মধ্যে আছে:

- ASP.NET Core API structure, controllers, services এবং repositories
- EF Core entity model, PostgreSQL schema এবং migrations
- Payment, reversal, receipt এবং due calculation
- PostgreSQL transaction ও advisory-lock based concurrency handling
- Redis collection-report cache
- React pages, forms, branch selector এবং Kendo grid adapter
- Automated test structure, README এবং decision documentation

## কীভাবে যাচাই করেছি

প্রতিটি module তৈরি হওয়ার পর code review করেছি এবং API/Swagger UI দিয়ে
endpoint পরীক্ষা করেছি। Health endpoint দিয়ে backend availability যাচাই করার
পর frontend আলাদাভাবে চালিয়ে UI flow পরীক্ষা করেছি। Branch, program, course,
student, admission, payment, reversal, dashboard এবং collection report
প্রতিটি flow-তে manual data entry দিয়ে পরীক্ষা করেছি।

Automated validation হিসেবে backend tests এবং frontend tests চালিয়েছি।
Concurrency, receipt allocation, overpayment, reversal এবং idempotency
সংক্রান্ত behaviour আলাদা করে যাচাই করেছি।

Manual testing-এর সময় পাওয়া সমস্যাগুলোও সংশোধন করেছি। যেমন Redis-backed
collection cache-এর কারণে stale data দেখা গেলে cache scope এবং API/browser
cache behaviour review করেছি। Student grid-এ branch/admission filtering না
রেখে global student list রাখার সিদ্ধান্ত নিয়েছি; branch filtering শুধু
dashboard, due collection এবং daily due/collection report-এর জন্য রেখেছি।

## AI কোথায় ভুল বা অসম্পূর্ণ ছিল

AI-generated code review করার সময় timezone handling, cache invalidation,
migration startup behaviour, branch default selection এবং API design-এর মতো
বিষয়গুলো পুনরায় যাচাই করতে হয়েছে। বিশেষ করে server timezone এবং Bangladesh
business timezone এক জিনিস নয়—এটি আলাদা করে test করে implementation ঠিক
করেছি।

Final repository-তে কেবল build, automated test এবং manual verification-এর
পর গ্রহণ করা code রাখা হয়েছে।
