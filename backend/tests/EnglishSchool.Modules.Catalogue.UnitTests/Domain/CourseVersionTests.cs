using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.Modules.Catalogue.Domain;

namespace EnglishSchool.Modules.Catalogue.UnitTests.Domain;

public sealed class CourseVersionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Author = Guid.CreateVersion7();
    private static readonly Guid Reviewer = Guid.CreateVersion7();
    private static readonly Func<string, string> Render = md => $"<p>{md}</p>";
    private static readonly IReadOnlySet<Guid> NoVideos = new HashSet<Guid>();

    private static LessonItemDetails Details(string title = "Item") =>
        new(title, IsGraded: false, IsFreePreview: false, EstimatedMinutes: 10, DueOffsetDays: null,
            UnlockRule.Always, MediaId: null, BodyMarkdown: null);

    private static LessonItemDetails ReadingDetails(string title = "Read") => Details(title) with { BodyMarkdown = "Hello" };

    private static CourseVersion Draft() => CourseVersion.CreateFirst(Guid.CreateVersion7(), Author, Now);

    /// <summary>A draft that passes the submit checks: one module with one reading.</summary>
    private static CourseVersion ReadyDraft()
    {
        var version = Draft();
        var module = version.AddModule("Week 1", 1, Now).Value;
        version.AddItem(module.Id, LessonItemType.Reading, ReadingDetails(), Now).IsSuccess.ShouldBeTrue();
        return version;
    }

    private static CourseVersion InReview()
    {
        var version = ReadyDraft();
        version.Submit(Author, Now, NoVideos).IsSuccess.ShouldBeTrue();
        return version;
    }

    private static CourseVersion Published()
    {
        var version = InReview();
        version.Publish(Reviewer, requireSecondReviewer: false, Render, Now).IsSuccess.ShouldBeTrue();
        return version;
    }

    // ---- Creation ----

    [Fact]
    public void First_version_is_an_empty_draft_numbered_one()
    {
        var version = Draft();

        version.Number.ShouldBe(1);
        version.Status.ShouldBe(VersionStatus.Draft);
        version.IsEditable.ShouldBeTrue();
        version.Modules.ShouldBeEmpty();
        version.CreatedByUserId.ShouldBe(Author);
    }

    // ---- Transitions ----

    [Fact]
    public void Submit_moves_a_complete_draft_to_review_and_records_who()
    {
        var version = ReadyDraft();

        var result = version.Submit(Author, Now.AddHours(1), NoVideos);

        result.IsSuccess.ShouldBeTrue();
        version.Status.ShouldBe(VersionStatus.InReview);
        version.SubmittedByUserId.ShouldBe(Author);
        version.SubmittedAt.ShouldBe(Now.AddHours(1));
        version.IsEditable.ShouldBeFalse();
    }

    [Fact]
    public void Return_sends_it_back_to_draft_with_the_comment()
    {
        var version = InReview();

        version.Return(Reviewer, "  Add a video.  ", Now).IsSuccess.ShouldBeTrue();

        version.Status.ShouldBe(VersionStatus.Draft);
        version.ReviewComment.ShouldBe("Add a video.");
        version.ReviewedByUserId.ShouldBe(Reviewer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Return_needs_a_comment(string comment)
    {
        var version = InReview();

        version.Return(Reviewer, comment, Now).Error.ShouldBe(CatalogueErrors.ReturnCommentRequired);
        version.Status.ShouldBe(VersionStatus.InReview);
    }

    [Fact]
    public void Resubmitting_after_a_return_clears_the_old_review()
    {
        var version = InReview();
        version.Return(Reviewer, "Fix it", Now);

        version.Submit(Author, Now, NoVideos).IsSuccess.ShouldBeTrue();

        version.ReviewComment.ShouldBeNull();
        version.ReviewedByUserId.ShouldBeNull();
    }

    [Fact]
    public void Publish_renders_readings_makes_it_immutable_and_raises_the_event()
    {
        var version = InReview();

        var result = version.Publish(Reviewer, requireSecondReviewer: false, Render, Now);

        result.IsSuccess.ShouldBeTrue();
        version.Status.ShouldBe(VersionStatus.Published);
        version.PublishedAt.ShouldBe(Now);
        version.ReviewedByUserId.ShouldBe(Reviewer);
        version.Modules[0].Items[0].BodyHtml.ShouldBe("<p>Hello</p>");
        var published = version.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<CourseVersionPublished>();
        published.CourseVersionId.ShouldBe(version.Id);
        published.CourseId.ShouldBe(version.CourseId);
        published.VersionNumber.ShouldBe(1);
        published.PublishedByUserId.ShouldBe(Reviewer);
    }

    [Fact]
    public void Author_may_publish_their_own_version_when_a_second_reviewer_is_not_required()
    {
        var version = InReview();

        version.Publish(Author, requireSecondReviewer: false, Render, Now).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void With_four_eyes_on_the_submitter_cannot_publish_but_someone_else_can()
    {
        var version = InReview();

        version.Publish(Author, requireSecondReviewer: true, Render, Now).Error
            .ShouldBe(CatalogueErrors.SecondReviewerRequired);
        version.Status.ShouldBe(VersionStatus.InReview);

        version.Publish(Reviewer, requireSecondReviewer: true, Render, Now).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Retire_takes_a_published_version_off_sale()
    {
        var version = Published();

        version.Retire(Now.AddDays(30)).IsSuccess.ShouldBeTrue();

        version.Status.ShouldBe(VersionStatus.Retired);
        version.RetiredAt.ShouldBe(Now.AddDays(30));
    }

    [Fact]
    public void Transitions_from_the_wrong_status_fail_and_change_nothing()
    {
        var draft = ReadyDraft();
        draft.Publish(Reviewer, false, Render, Now).Error.ShouldBe(CatalogueErrors.VersionNotInReview);
        draft.Return(Reviewer, "x", Now).Error.ShouldBe(CatalogueErrors.VersionNotInReview);
        draft.Retire(Now).Error.ShouldBe(CatalogueErrors.VersionNotPublished);
        draft.Status.ShouldBe(VersionStatus.Draft);

        var review = InReview();
        review.Submit(Author, Now, NoVideos).Error.ShouldBe(CatalogueErrors.VersionNotDraft);
        review.Retire(Now).Error.ShouldBe(CatalogueErrors.VersionNotPublished);
        review.Status.ShouldBe(VersionStatus.InReview);

        var published = Published();
        published.Submit(Author, Now, NoVideos).Error.ShouldBe(CatalogueErrors.VersionNotDraft);
        published.Publish(Reviewer, false, Render, Now).Error.ShouldBe(CatalogueErrors.VersionNotInReview);
        published.Return(Reviewer, "x", Now).Error.ShouldBe(CatalogueErrors.VersionNotInReview);
        published.Status.ShouldBe(VersionStatus.Published);

        var retired = Published();
        retired.Retire(Now);
        retired.Retire(Now).Error.ShouldBe(CatalogueErrors.VersionNotPublished);
        retired.Submit(Author, Now, NoVideos).Error.ShouldBe(CatalogueErrors.VersionNotDraft);
        retired.Status.ShouldBe(VersionStatus.Retired);
    }

    // ---- Only drafts can be edited ----

    public static TheoryData<string> NonDraftStatuses => ["InReview", "Published", "Retired"];

    [Theory]
    [MemberData(nameof(NonDraftStatuses))]
    public void Every_edit_is_refused_unless_the_version_is_a_draft(string status)
    {
        var version = status switch
        {
            "InReview" => InReview(),
            "Published" => Published(),
            _ => RetiredVersion(),
        };
        var module = version.Modules[0];
        var item = module.Items[0];
        var notEditable = CatalogueErrors.VersionNotEditable;

        version.AddModule("New", 2, Now).Error.ShouldBe(notEditable);
        version.UpdateModule(module.Id, "Renamed", 1, Now).Error.ShouldBe(notEditable);
        version.RemoveModule(module.Id, Now).Error.ShouldBe(notEditable);
        version.ReorderModules([module.Id], Now).Error.ShouldBe(notEditable);
        version.AddItem(module.Id, LessonItemType.Reading, ReadingDetails(), Now).Error.ShouldBe(notEditable);
        version.UpdateItem(item.Id, ReadingDetails("Changed"), Now).Error.ShouldBe(notEditable);
        version.RemoveItem(item.Id, Now).Error.ShouldBe(notEditable);
        version.ReorderItems(module.Id, [item.Id], Now).Error.ShouldBe(notEditable);
        version.MoveItem(item.Id, module.Id, 0, Now).Error.ShouldBe(notEditable);

        version.Modules.ShouldHaveSingleItem().Title.ShouldBe("Week 1");
        version.Modules[0].Items.ShouldHaveSingleItem().Title.ShouldBe("Read");
    }

    private static CourseVersion RetiredVersion()
    {
        var version = Published();
        version.Retire(Now);
        return version;
    }

    // ---- Editing ----

    [Fact]
    public void Edits_touch_updated_at_so_the_row_version_changes()
    {
        var version = Draft();

        version.AddModule("Week 1", 1, Now.AddMinutes(5));

        version.UpdatedAt.ShouldBe(Now.AddMinutes(5));
    }

    [Fact]
    public void Modules_and_items_keep_their_order_and_renumber_after_removal()
    {
        var version = Draft();
        var a = version.AddModule("A", 1, Now).Value;
        var b = version.AddModule("B", 2, Now).Value;
        var c = version.AddModule("C", 3, Now).Value;
        var i1 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("1"), Now).Value;
        var i2 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("2"), Now).Value;
        var i3 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("3"), Now).Value;

        version.RemoveModule(b.Id, Now).IsSuccess.ShouldBeTrue();
        version.RemoveItem(i2.Id, Now).IsSuccess.ShouldBeTrue();

        version.Modules.Select(m => (m.Title, m.SortOrder)).ShouldBe([("A", 0), ("C", 1)]);
        version.Modules[0].Items.Select(i => (i.Id, i.SortOrder)).ShouldBe([(i1.Id, 0), (i3.Id, 1)]);
        c.SortOrder.ShouldBe(1);
    }

    [Fact]
    public void Reorder_sets_the_whole_order()
    {
        var version = Draft();
        var a = version.AddModule("A", 1, Now).Value;
        var b = version.AddModule("B", 1, Now).Value;
        var i1 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("1"), Now).Value;
        var i2 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("2"), Now).Value;

        version.ReorderModules([b.Id, a.Id], Now).IsSuccess.ShouldBeTrue();
        version.ReorderItems(a.Id, [i2.Id, i1.Id], Now).IsSuccess.ShouldBeTrue();

        version.Modules.Select(m => m.Title).ShouldBe(["B", "A"]);
        version.Modules[1].Items.Select(i => i.Title).ShouldBe(["2", "1"]);
    }

    [Theory]
    [InlineData("0")]       // one missing
    [InlineData("0,0")]     // duplicate instead of the other
    [InlineData("0,1,1")]   // duplicate extra
    [InlineData("0,1,2")]   // unknown extra (index 2 is a random id)
    public void Reorder_refuses_anything_but_a_permutation(string pickList)
    {
        var picks = pickList.Split(',').Select(int.Parse).ToArray();
        var version = Draft();
        var a = version.AddModule("A", 1, Now).Value;
        var b = version.AddModule("B", 1, Now).Value;
        var i1 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("1"), Now).Value;
        var i2 = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("2"), Now).Value;
        Guid[] modules = [a.Id, b.Id, Guid.CreateVersion7()];
        Guid[] items = [i1.Id, i2.Id, Guid.CreateVersion7()];

        version.ReorderModules(picks.Select(p => modules[p]).ToList(), Now).Error.ShouldBe(CatalogueErrors.OrderMismatch);
        version.ReorderItems(a.Id, picks.Select(p => items[p]).ToList(), Now).Error.ShouldBe(CatalogueErrors.OrderMismatch);

        version.Modules.Select(m => m.Title).ShouldBe(["A", "B"]);
        version.Modules[0].Items.Select(i => i.Title).ShouldBe(["1", "2"]);
    }

    [Fact]
    public void Move_item_puts_it_in_another_module_at_the_given_place()
    {
        var version = Draft();
        var a = version.AddModule("A", 1, Now).Value;
        var b = version.AddModule("B", 2, Now).Value;
        var moving = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("move"), Now).Value;
        var stays = version.AddItem(a.Id, LessonItemType.Reading, ReadingDetails("stay"), Now).Value;
        version.AddItem(b.Id, LessonItemType.Reading, ReadingDetails("b1"), Now);
        version.AddItem(b.Id, LessonItemType.Reading, ReadingDetails("b2"), Now);

        version.MoveItem(moving.Id, b.Id, 1, Now).IsSuccess.ShouldBeTrue();

        version.Modules[0].Items.ShouldHaveSingleItem().Id.ShouldBe(stays.Id);
        version.Modules[0].Items[0].SortOrder.ShouldBe(0);
        version.Modules[1].Items.Select(i => i.Title).ShouldBe(["b1", "move", "b2"]);
        version.Modules[1].Items.Select(i => i.SortOrder).ShouldBe([0, 1, 2]);
        moving.ModuleId.ShouldBe(b.Id);
    }

    [Fact]
    public void Unknown_module_or_item_is_not_found()
    {
        var version = ReadyDraft();
        var missing = Guid.CreateVersion7();

        version.UpdateModule(missing, "x", 1, Now).Error.ShouldBe(CatalogueErrors.ModuleNotFound);
        version.RemoveModule(missing, Now).Error.ShouldBe(CatalogueErrors.ModuleNotFound);
        version.AddItem(missing, LessonItemType.Reading, ReadingDetails(), Now).Error.ShouldBe(CatalogueErrors.ModuleNotFound);
        version.ReorderItems(missing, [], Now).Error.ShouldBe(CatalogueErrors.ModuleNotFound);
        version.UpdateItem(missing, ReadingDetails(), Now).Error.ShouldBe(CatalogueErrors.ItemNotFound);
        version.RemoveItem(missing, Now).Error.ShouldBe(CatalogueErrors.ItemNotFound);
        version.MoveItem(missing, version.Modules[0].Id, 0, Now).Error.ShouldBe(CatalogueErrors.ItemNotFound);
        version.MoveItem(version.Modules[0].Items[0].Id, missing, 0, Now).Error.ShouldBe(CatalogueErrors.ModuleNotFound);
    }

    // ---- Item rules ----

    [Theory]
    [InlineData(LessonItemType.Video, false)]
    [InlineData(LessonItemType.Reading, false)]
    [InlineData(LessonItemType.Download, false)]
    [InlineData(LessonItemType.Quiz, true)]
    [InlineData(LessonItemType.Assignment, true)]
    [InlineData(LessonItemType.Speaking, true)]
    public void Only_quizzes_assignments_and_speaking_can_be_graded(LessonItemType type, bool allowed)
    {
        var version = Draft();
        var module = version.AddModule("A", 1, Now).Value;

        var result = version.AddItem(module.Id, type, Details() with { IsGraded = true }, Now);

        result.IsSuccess.ShouldBe(allowed);
        if (!allowed)
        {
            result.Error!.Code.ShouldBe("catalogue.field_not_for_type");
            result.Error.Fields!.Keys.ShouldBe(["isGraded"]);
            module.Items.ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData(LessonItemType.Video, true)]
    [InlineData(LessonItemType.Download, true)]
    [InlineData(LessonItemType.Reading, false)]
    [InlineData(LessonItemType.Quiz, false)]
    public void Only_videos_and_downloads_take_media(LessonItemType type, bool allowed)
    {
        var version = Draft();
        var module = version.AddModule("A", 1, Now).Value;

        var result = version.AddItem(module.Id, type, Details() with { MediaId = Guid.CreateVersion7() }, Now);

        result.IsSuccess.ShouldBe(allowed);
    }

    [Theory]
    [InlineData(LessonItemType.Reading, true)]
    [InlineData(LessonItemType.Video, false)]
    [InlineData(LessonItemType.Speaking, false)]
    public void Only_readings_take_a_body(LessonItemType type, bool allowed)
    {
        var version = Draft();
        var module = version.AddModule("A", 1, Now).Value;

        var result = version.AddItem(module.Id, type, Details() with { BodyMarkdown = "text" }, Now);

        result.IsSuccess.ShouldBe(allowed);
    }

    [Fact]
    public void A_refused_item_update_changes_nothing()
    {
        var version = ReadyDraft();
        var item = version.Modules[0].Items[0];

        var result = version.UpdateItem(item.Id, ReadingDetails("New title") with { IsGraded = true }, Now);

        result.IsFailure.ShouldBeTrue();
        item.Title.ShouldBe("Read");
        item.IsGraded.ShouldBeFalse();
    }

    [Fact]
    public void Updating_a_reading_clears_html_until_the_next_publish()
    {
        var published = Published();
        var draft = CourseVersion.CreateDraftFrom(published, 2, Author, Now).Value;
        var item = draft.Modules[0].Items[0];

        draft.UpdateItem(item.Id, ReadingDetails() with { BodyMarkdown = "Changed" }, Now).IsSuccess.ShouldBeTrue();

        item.BodyMarkdown.ShouldBe("Changed");
        item.BodyHtml.ShouldBeNull();
    }

    // ---- Submit checks ----

    [Fact]
    public void An_empty_version_cannot_be_submitted()
    {
        var version = Draft();

        var error = version.Submit(Author, Now, NoVideos).Error!;

        error.Code.ShouldBe("catalogue.version_incomplete");
        error.Fields!["version"].ShouldBe([CatalogueErrors.NoModules]);
        version.Status.ShouldBe(VersionStatus.Draft);
    }

    [Fact]
    public void Submit_lists_every_problem_by_module_and_item()
    {
        var version = Draft();
        var empty = version.AddModule("Empty", 1, Now).Value;
        var module = version.AddModule("Week 2", 2, Now).Value;
        var video = version.AddItem(module.Id, LessonItemType.Video, Details("Video") with
        {
            UnlockRule = UnlockRule.AfterPrevious, // first item of the course: nothing before it
        }, Now).Value;
        var reading = version.AddItem(module.Id, LessonItemType.Reading, Details("Reading"), Now).Value;
        var fine = version.AddItem(module.Id, LessonItemType.Quiz, Details("Quiz") with
        {
            UnlockRule = UnlockRule.AfterPrevious,
        }, Now).Value;

        var problems = version.Submit(Author, Now, NoVideos).Error!.Fields!;

        problems[empty.Id.ToString()].ShouldBe([CatalogueErrors.ModuleEmpty]);
        problems[video.Id.ToString()].ShouldBe([CatalogueErrors.VideoMissing, CatalogueErrors.NoPreviousItem], ignoreOrder: true);
        problems[reading.Id.ToString()].ShouldBe([CatalogueErrors.ReadingEmpty]);
        problems.ShouldNotContainKey(fine.Id.ToString());
        version.Status.ShouldBe(VersionStatus.Draft);
    }

    [Fact]
    public void Placeholder_items_and_downloads_without_files_do_not_block_review()
    {
        var version = Draft();
        var module = version.AddModule("A", 1, Now).Value;
        foreach (var type in new[] { LessonItemType.Download, LessonItemType.Quiz, LessonItemType.Assignment, LessonItemType.Speaking })
        {
            version.AddItem(module.Id, type, Details(type.ToString()), Now).IsSuccess.ShouldBeTrue();
        }

        version.Submit(Author, Now, NoVideos).IsSuccess.ShouldBeTrue();
    }

    // ---- New version ----

    [Fact]
    public void New_version_deep_copies_a_published_one_with_new_ids()
    {
        var published = Published();
        var source = published.Modules[0];

        var draft = CourseVersion.CreateDraftFrom(published, 2, Reviewer, Now.AddDays(1)).Value;

        draft.Id.ShouldNotBe(published.Id);
        draft.CourseId.ShouldBe(published.CourseId);
        draft.Number.ShouldBe(2);
        draft.Status.ShouldBe(VersionStatus.Draft);
        draft.CreatedByUserId.ShouldBe(Reviewer);
        draft.SubmittedByUserId.ShouldBeNull();
        var copy = draft.Modules.ShouldHaveSingleItem();
        copy.Id.ShouldNotBe(source.Id);
        copy.CourseVersionId.ShouldBe(draft.Id);
        copy.Title.ShouldBe(source.Title);
        var item = copy.Items.ShouldHaveSingleItem();
        item.Id.ShouldNotBe(source.Items[0].Id);
        item.ModuleId.ShouldBe(copy.Id);
        item.BodyMarkdown.ShouldBe("Hello");
        item.BodyHtml.ShouldBeNull();
        draft.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Editing_the_new_draft_leaves_the_published_version_alone()
    {
        var published = Published();
        var draft = CourseVersion.CreateDraftFrom(published, 2, Author, Now).Value;

        draft.UpdateModule(draft.Modules[0].Id, "Changed", 1, Now);
        draft.AddModule("Extra", 2, Now);

        published.Modules.ShouldHaveSingleItem().Title.ShouldBe("Week 1");
    }

    [Fact]
    public void Only_a_published_version_can_be_copied()
    {
        CourseVersion.CreateDraftFrom(InReview(), 2, Author, Now).Error.ShouldBe(CatalogueErrors.VersionNotPublished);
        CourseVersion.CreateDraftFrom(ReadyDraft(), 2, Author, Now).Error.ShouldBe(CatalogueErrors.VersionNotPublished);
    }
}
