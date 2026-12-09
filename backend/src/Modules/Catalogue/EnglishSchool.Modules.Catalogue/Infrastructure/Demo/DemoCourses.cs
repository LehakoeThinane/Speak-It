using EnglishSchool.Modules.Catalogue.Domain;

namespace EnglishSchool.Modules.Catalogue.Infrastructure.Demo;

/// <summary>One lesson item of a demo course. Days is "opens after n days" (null: open from the start).</summary>
internal sealed record DemoItem(
    LessonItemType Type, string Title, int Minutes, string? Body = null, bool FreePreview = false, int? OpensAfterDays = null);

internal sealed record DemoModule(int Week, string Title, IReadOnlyList<DemoItem> Items);

internal sealed record DemoCourse(
    string TrackCode, CefrLevel Level, string Slug, string Title, string Summary, IReadOnlyList<DemoModule> Modules);

/// <summary>
/// Demo courses for local development and client demos (Development only; see <see cref="DemoCourseSeeder"/>).
/// The adult courses are written for learners who start with no English, such as a business owner in Egypt:
/// every new word is translated, and the examples come from running a small import/export business.
/// Videos are left out because they need an uploaded file; quizzes, speaking and assignments are placeholders
/// until Stage 5.
/// </summary>
internal static class DemoCourses
{
    public static readonly IReadOnlyList<DemoCourse> All =
    [
        new(
            "adults",
            CefrLevel.A1,
            "english-from-zero",
            "English from Zero",
            "For complete beginners. Start with your very first words. Every new word is translated into Arabic and French, so you are never lost.",
            [
                new(1, "Hello and goodbye",
                [
                    new(LessonItemType.Reading, "Your first English words", 10, """
                        ## Hello!

                        These are the first words you need. Read each word, then say it out loud.

                        | English | العربية | Français |
                        | --- | --- | --- |
                        | Hello | مرحبا | Bonjour |
                        | Goodbye | مع السلامة | Au revoir |
                        | Please | من فضلك | S'il vous plaît |
                        | Thank you | شكرا | Merci |
                        | Yes | نعم | Oui |
                        | No | لا | Non |

                        ### Try it

                        - Someone says **"Hello!"** You say: **"Hello!"**
                        - Someone helps you. You say: **"Thank you!"**
                        - You leave. You say: **"Goodbye!"**
                        """, FreePreview: true),
                    new(LessonItemType.Reading, "How are you?", 10, """
                        ## How are you?

                        People often ask **"How are you?"** after "Hello".

                        > **A:** Hello! How are you?
                        >
                        > **B:** I'm fine, thank you. And you?
                        >
                        > **A:** I'm fine too. Thank you!

                        | English | العربية | Français |
                        | --- | --- | --- |
                        | How are you? | كيف حالك؟ | Comment allez-vous ? |
                        | I'm fine | أنا بخير | Je vais bien |
                        | And you? | وأنت؟ | Et vous ? |
                        """),
                    new(LessonItemType.Speaking, "Say hello", 5),
                    new(LessonItemType.Quiz, "Check: greetings", 5),
                ]),
                new(2, "Numbers 1 to 20",
                [
                    new(LessonItemType.Reading, "Counting from 1 to 10", 15, """
                        ## Numbers 1 to 10

                        | Number | English | العربية | Français |
                        | --- | --- | --- | --- |
                        | 1 | one | واحد | un |
                        | 2 | two | اثنان | deux |
                        | 3 | three | ثلاثة | trois |
                        | 4 | four | أربعة | quatre |
                        | 5 | five | خمسة | cinq |
                        | 6 | six | ستة | six |
                        | 7 | seven | سبعة | sept |
                        | 8 | eight | ثمانية | huit |
                        | 9 | nine | تسعة | neuf |
                        | 10 | ten | عشرة | dix |

                        **Tip:** say your phone number in English, one number at a time.
                        """),
                    new(LessonItemType.Reading, "Numbers 11 to 20", 15, """
                        ## Numbers 11 to 20

                        eleven (11), twelve (12), thirteen (13), fourteen (14), fifteen (15),
                        sixteen (16), seventeen (17), eighteen (18), nineteen (19), twenty (20).

                        Most numbers from 13 to 19 end in **-teen**: thir**teen**, four**teen**, fif**teen**.
                        """),
                    new(LessonItemType.Quiz, "Check: numbers", 5),
                ]),
                new(3, "All about me",
                [
                    new(LessonItemType.Reading, "My name is… I am from…", 15, """
                        ## Talking about yourself

                        > My name is **Aliah**. I am from **Egypt**. I live in **Cairo**. I have a small business.

                        | English | العربية | Français |
                        | --- | --- | --- |
                        | My name is… | اسمي… | Je m'appelle… |
                        | I am from… | أنا من… | Je viens de… |
                        | I live in… | أسكن في… | J'habite à… |
                        | I have a business | عندي شركة | J'ai une entreprise |

                        Now write four sentences about **you**.
                        """, OpensAfterDays: 7),
                    new(LessonItemType.Speaking, "Introduce yourself", 10, OpensAfterDays: 7),
                ]),
            ]),

        new(
            "adults",
            CefrLevel.A2,
            "english-for-import-export",
            "English for Import and Export",
            "For business owners who buy and sell abroad. Talk to suppliers, ask for prices, place orders and follow your shipments, with key words translated into Arabic.",
            [
                new(1, "Introducing your business",
                [
                    new(LessonItemType.Reading, "Meet Aliah from Nile Trading", 10, """
                        ## Meet Aliah

                        Aliah runs **Nile Trading**, a small import and export company in Cairo. Today she calls a new
                        supplier in Turkey for the first time.

                        > **Aliah:** Good morning. My name is Aliah Hassan. I'm calling from Nile Trading in Egypt.
                        >
                        > **Mehmet:** Good morning, Ms Hassan. How can I help you?
                        >
                        > **Aliah:** We import cotton towels. I'd like some information about your products.

                        ### Key words

                        | English | العربية |
                        | --- | --- |
                        | company | شركة |
                        | supplier | مورّد |
                        | product | منتج |
                        | to import | يستورد |
                        | to export | يصدّر |
                        """, FreePreview: true),
                    new(LessonItemType.Reading, "Useful phrases for the first call", 10, """
                        ## Starting a business call

                        - **Good morning. My name is… I'm calling from…**
                        - **We import / export…**
                        - **I'd like some information about…**
                        - **Could you send me your catalogue, please?**
                        - **Thank you for your time.**

                        "I'd like" means "I would like". It is polite, so it is good for business.
                        """),
                    new(LessonItemType.Speaking, "Introduce your company", 10),
                ]),
                new(2, "Prices and quantities",
                [
                    new(LessonItemType.Reading, "Asking for a price", 15, """
                        ## How much is it?

                        > **Aliah:** How much is one towel?
                        >
                        > **Mehmet:** It's four dollars per unit.
                        >
                        > **Aliah:** And if we order two thousand units?
                        >
                        > **Mehmet:** Then the price is three dollars fifty per unit.

                        | English | العربية |
                        | --- | --- |
                        | price | سعر |
                        | quantity | كمية |
                        | per unit | للوحدة |
                        | discount | خصم |
                        | minimum order | الحد الأدنى للطلب |
                        """),
                    new(LessonItemType.Reading, "Big numbers in business", 10, """
                        ## Hundreds and thousands

                        - 100: **one hundred**
                        - 250: **two hundred and fifty**
                        - 1,000: **one thousand**
                        - 2,500: **two thousand five hundred**
                        - 10,000: **ten thousand**

                        **Tip:** in English, a comma separates thousands (2,500) and a point shows decimals ($3.50).
                        """),
                    new(LessonItemType.Quiz, "Check: prices and numbers", 5),
                ]),
                new(3, "Writing to suppliers",
                [
                    new(LessonItemType.Reading, "A simple order email", 15, """
                        ## Placing an order by email

                        > **Subject:** Order: 2,000 cotton towels
                        >
                        > Dear Mr Yilmaz,
                        >
                        > Thank you for your quotation. We would like to order **2,000 white cotton towels** at
                        > **$3.50 per unit**.
                        >
                        > Please send us the invoice and the delivery date.
                        >
                        > Kind regards,
                        >
                        > Aliah Hassan, Nile Trading

                        | English | العربية |
                        | --- | --- |
                        | quotation | عرض سعر |
                        | order | طلب |
                        | invoice | فاتورة |
                        | delivery date | تاريخ التسليم |
                        """, OpensAfterDays: 7),
                    new(LessonItemType.Assignment, "Write your first order email", 20, OpensAfterDays: 7),
                ]),
                new(4, "Shipping and delivery",
                [
                    new(LessonItemType.Reading, "When will it arrive?", 15, """
                        ## Following a shipment

                        > **Aliah:** When will the shipment leave Istanbul?
                        >
                        > **Mehmet:** It leaves on Monday. It should arrive in Alexandria in about ten days.
                        >
                        > **Aliah:** Could you send me the tracking number, please?

                        | English | العربية |
                        | --- | --- |
                        | shipment | شحنة |
                        | to arrive | يصل |
                        | port | ميناء |
                        | customs | الجمارك |
                        | tracking number | رقم التتبع |
                        """, OpensAfterDays: 14),
                    new(LessonItemType.Quiz, "Check: shipping words", 5, OpensAfterDays: 14),
                ]),
            ]),

        new(
            "kids",
            CefrLevel.A1,
            "kids-hello-world",
            "Kids English: Hello, World!",
            "Colours, animals and family for young learners, with short readings, games and lots of speaking.",
            [
                new(1, "Colours",
                [
                    new(LessonItemType.Reading, "The colours of the rainbow", 10, """
                        ## Colours

                        **Red**, **orange**, **yellow**, **green**, **blue** and **purple**.

                        - The sun is **yellow**.
                        - The grass is **green**.
                        - The sky is **blue**.

                        What colour is your bag?
                        """, FreePreview: true),
                    new(LessonItemType.Speaking, "Say your favourite colour", 5),
                ]),
                new(2, "Animals",
                [
                    new(LessonItemType.Reading, "At the zoo", 10, """
                        ## At the zoo

                        I can see a **lion**, an **elephant**, a **giraffe** and a **monkey**.

                        - The elephant is **big**.
                        - The monkey is **funny**.
                        - The giraffe is **tall**.
                        """),
                    new(LessonItemType.Quiz, "Which animal is it?", 5),
                ]),
                new(3, "My family",
                [
                    new(LessonItemType.Reading, "This is my family", 10, """
                        ## My family

                        This is my **mother**. This is my **father**. I have one **brother** and one **sister**.

                        Who is in your family?
                        """, OpensAfterDays: 7),
                    new(LessonItemType.Speaking, "Tell us about your family", 5, OpensAfterDays: 7),
                ]),
            ]),

        new(
            "teens",
            CefrLevel.A2,
            "everyday-english-for-teens",
            "Everyday English for Teens",
            "Talk about your day, your hobbies and your plans with friends from around the world.",
            [
                new(1, "My day",
                [
                    new(LessonItemType.Reading, "A day in my life", 10, """
                        ## A day in my life

                        I **wake up** at seven o'clock. I **have breakfast** and I **go to school** by bus.
                        After school I **do my homework** and then I **meet my friends**.

                        Use the present simple for things you do every day.
                        """, FreePreview: true),
                    new(LessonItemType.Quiz, "Check: daily routines", 5),
                ]),
                new(2, "Hobbies and music",
                [
                    new(LessonItemType.Reading, "What do you like doing?", 10, """
                        ## Hobbies

                        - I **love** playing football.
                        - I **like** listening to music.
                        - I **don't like** getting up early!

                        After *love*, *like* and *don't like*, use the **-ing** form: playing, listening, getting.
                        """),
                    new(LessonItemType.Speaking, "Talk about your hobbies", 10),
                ]),
                new(3, "Making plans",
                [
                    new(LessonItemType.Reading, "Are you free on Saturday?", 10, """
                        ## Making plans

                        > **A:** Are you free on Saturday?
                        >
                        > **B:** Yes! What do you want to do?
                        >
                        > **A:** Let's go to the cinema.
                        >
                        > **B:** Great idea. See you at four!
                        """, OpensAfterDays: 7),
                    new(LessonItemType.Assignment, "Write a message to a friend", 15, OpensAfterDays: 7),
                ]),
            ]),
    ];
}
