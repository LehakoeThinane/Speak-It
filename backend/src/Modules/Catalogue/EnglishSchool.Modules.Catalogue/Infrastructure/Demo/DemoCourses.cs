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
/// "English from Zero" is written for adults who start with no English: every new word is translated.
/// "Business English: First Steps" covers everyday work situations.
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

                        > My name is **Ana**. I am from **Brazil**. I live in **São Paulo**. I work in a shop.

                        | English | العربية | Français |
                        | --- | --- | --- |
                        | My name is… | اسمي… | Je m'appelle… |
                        | I am from… | أنا من… | Je viens de… |
                        | I live in… | أسكن في… | J'habite à… |
                        | I work in… | أعمل في… | Je travaille dans… |

                        Now write four sentences about **you**.
                        """, OpensAfterDays: 7),
                    new(LessonItemType.Speaking, "Introduce yourself", 10, OpensAfterDays: 7),
                ]),
            ]),

        new(
            "adults",
            CefrLevel.A2,
            "business-english-first-steps",
            "Business English: First Steps",
            "English for work: introduce yourself and your company, make phone calls, write clear emails and talk about prices and dates.",
            [
                new(1, "Introductions at work",
                [
                    new(LessonItemType.Reading, "Nice to meet you", 10, """
                        ## Meeting a new colleague

                        > **Sam:** Hello, I'm Sam Okafor. I work in sales.
                        >
                        > **Maria:** Nice to meet you, Sam. I'm Maria Costa, the office manager.
                        >
                        > **Sam:** Nice to meet you too. How long have you worked here?
                        >
                        > **Maria:** About three years.

                        ### Key words

                        - **colleague**: a person you work with
                        - **department**: a part of a company, for example sales or finance
                        - **manager**: the person who leads a team
                        """, FreePreview: true),
                    new(LessonItemType.Reading, "Talking about your job", 10, """
                        ## What do you do?

                        - **I work for** a small company / a bank / a school.
                        - **I'm responsible for** customers / orders / the website.
                        - **My company makes / sells** furniture / software / clothes.

                        Use the present simple for your job and your normal work.
                        """),
                    new(LessonItemType.Speaking, "Introduce yourself and your job", 10),
                ]),
                new(2, "On the phone",
                [
                    new(LessonItemType.Reading, "Making a business call", 15, """
                        ## Calling a company

                        > **Receptionist:** Good morning, Brightway Supplies. How can I help you?
                        >
                        > **Caller:** Good morning. Could I speak to Mr Daniels, please?
                        >
                        > **Receptionist:** I'm sorry, he's in a meeting. Can I take a message?
                        >
                        > **Caller:** Yes, please. Could you ask him to call me back this afternoon?

                        ### Useful phrases

                        - **Could I speak to…, please?**
                        - **Can I take a message?**
                        - **Could you spell that, please?**
                        - **I'll call back later.**
                        """),
                    new(LessonItemType.Reading, "Numbers, prices and dates", 10, """
                        ## Saying numbers clearly

                        - $250: **two hundred and fifty dollars**
                        - 1,500 units: **one thousand five hundred units**
                        - 3 March: **the third of March**
                        - 14:30: **half past two in the afternoon**

                        **Tip:** a comma separates thousands (1,500) and a point shows decimals ($3.50).
                        """),
                    new(LessonItemType.Quiz, "Check: phone phrases and numbers", 5),
                ]),
                new(3, "Emails",
                [
                    new(LessonItemType.Reading, "A short, clear email", 15, """
                        ## Writing a work email

                        > **Subject:** Meeting on Thursday
                        >
                        > Dear Ms Costa,
                        >
                        > Thank you for your message. I can meet on **Thursday at 10:00**.
                        >
                        > Please let me know if this time suits you.
                        >
                        > Kind regards,
                        >
                        > Sam Okafor

                        Start with **Dear…**, say why you are writing, and finish with **Kind regards**.
                        """, OpensAfterDays: 7),
                    new(LessonItemType.Assignment, "Write an email to arrange a meeting", 20, OpensAfterDays: 7),
                ]),
                new(4, "Meetings",
                [
                    new(LessonItemType.Reading, "Taking part in a meeting", 15, """
                        ## Speaking up in meetings

                        - **I think…** / **In my opinion…**
                        - **I agree.** / **I'm not sure I agree.**
                        - **Could you repeat that, please?**
                        - **Let's move on to the next point.**
                        """, OpensAfterDays: 14),
                    new(LessonItemType.Quiz, "Check: meeting phrases", 5, OpensAfterDays: 14),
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
