using System.Net;

namespace EnglishSchool.Modules.Notifications;

/// <summary>
/// Stage 1a email templates, in simple English. Translation and a proper template store come with the full
/// Notifications module (Stage 6). Everything inserted into HTML is encoded.
/// </summary>
internal static class Templates
{
    public static EmailMessage ConfirmEmail(string to, string link) => new(
        to,
        "Please confirm your email address",
        $"""
        Welcome!

        Please confirm your email address by opening this link:
        {link}

        The link works for 24 hours. If you did not sign up, you can ignore this email.
        """,
        Html(
            "Please confirm your email address",
            $"""
            <p>Welcome!</p>
            <p>Please confirm your email address:</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Confirm my email address</a></p>
            <p>The link works for 24 hours. If you did not sign up, you can ignore this email.</p>
            """));

    public static EmailMessage AlreadyRegistered(string to, string signInLink, string resetLink) => new(
        to,
        "You already have an account",
        $"""
        Someone (probably you) tried to sign up with this email address, but you already have an account.

        Sign in: {signInLink}
        Forgot your password? {resetLink}

        If this wasn't you, you can ignore this email. Your account has not changed.
        """,
        Html(
            "You already have an account",
            $"""
            <p>Someone (probably you) tried to sign up with this email address, but you already have an account.</p>
            <p><a href="{WebUtility.HtmlEncode(signInLink)}">Sign in</a> ·
               <a href="{WebUtility.HtmlEncode(resetLink)}">Reset your password</a></p>
            <p>If this wasn't you, you can ignore this email. Your account has not changed.</p>
            """));

    public static EmailMessage StaffInvitation(string to, string link) => new(
        to,
        "You're invited to join the teaching team",
        $"""
        You have been invited to join as a member of staff.

        Open this link to choose your password:
        {link}

        After that you will set up two-step sign-in with an authenticator app. The link works for 24 hours; ask an
        admin to send a new one if it runs out. If you weren't expecting this, you can ignore this email.
        """,
        Html(
            "You're invited to join the teaching team",
            $"""
            <p>You have been invited to join as a member of staff.</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Choose my password</a></p>
            <p>After that you will set up two-step sign-in with an authenticator app. The link works for 24 hours;
               ask an admin to send a new one if it runs out. If you weren't expecting this, you can ignore this email.</p>
            """));

    public static EmailMessage ResetPassword(string to, string link) => new(
        to,
        "Reset your password",
        $"""
        You asked to reset your password. Open this link to choose a new one:
        {link}

        The link works for 24 hours. If you did not ask for this, you can ignore this email; your password has not changed.
        """,
        Html(
            "Reset your password",
            $"""
            <p>You asked to reset your password.</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Choose a new password</a></p>
            <p>The link works for 24 hours. If you did not ask for this, you can ignore this email; your password has not changed.</p>
            """));

    public static EmailMessage TrialStarted(string to, string course, string endsOn, string link) => new(
        to,
        $"Your free trial of {course} has started",
        $"""
        Your free trial of "{course}" has started. It ends on {endsOn} (UTC).

        Start learning: {link}

        You don't need to do anything when it ends. Access simply stops; nothing is charged.
        """,
        Html(
            "Your free trial has started",
            $"""
            <p>Your free trial of <strong>{WebUtility.HtmlEncode(course)}</strong> has started. It ends on {WebUtility.HtmlEncode(endsOn)} (UTC).</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Start learning</a></p>
            <p>You don't need to do anything when it ends. Access simply stops; nothing is charged.</p>
            """));

    public static EmailMessage TrialEndingSoon(string to, string course, string endsOn, string link) => new(
        to,
        $"Your free trial of {course} ends soon",
        $"""
        Your free trial of "{course}" ends on {endsOn} (UTC).

        Keep learning while it lasts: {link}
        """,
        Html(
            "Your free trial ends soon",
            $"""
            <p>Your free trial of <strong>{WebUtility.HtmlEncode(course)}</strong> ends on {WebUtility.HtmlEncode(endsOn)} (UTC).</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">Keep learning</a></p>
            """));

    public static EmailMessage TrialEnded(string to, string course, string link) => new(
        to,
        $"Your free trial of {course} has ended",
        $"""
        Your free trial of "{course}" has ended. Progress and notes are kept.

        See your courses: {link}
        """,
        Html(
            "Your free trial has ended",
            $"""
            <p>Your free trial of <strong>{WebUtility.HtmlEncode(course)}</strong> has ended. Progress and notes are kept.</p>
            <p><a href="{WebUtility.HtmlEncode(link)}">See your courses</a></p>
            """));

    private static string Html(string title, string body) => $"""
        <!doctype html>
        <html lang="en"><head><meta charset="utf-8"><title>{WebUtility.HtmlEncode(title)}</title></head>
        <body style="font-family: sans-serif; font-size: 16px; line-height: 1.5;">{body}</body></html>
        """;
}
