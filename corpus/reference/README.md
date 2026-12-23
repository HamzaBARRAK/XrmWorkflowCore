# Reference workflows (exported from a test environment, anonymized)

These files are the `WMREF-*` reference workflows of Dataverse Workflow Migrator, read from a Dynamics 365 trial environment
used only for testing. They contain **no customer data**: the workflows were made for the tests, most of them by the
`DwmLab setup` tool of Dataverse Workflow Migrator, WMREF-05 and WMREF-10 by hand in the classic designer.

Before they were added here, every identifier of the environment was replaced:

- workflow ids: `000000NN-0000-0000-0000-000000000000`, where `NN` is the number of the workflow (`0000013a` for WMREF-13a);
  the same id is used in the `x:Class` name of the XAML and in the "Start child workflow" step of WMREF-13b;
- other record ids (user, e-mail template): `a0000000-0000-0000-0000-00000000000N`;
- the user name in the Assign step of WMREF-05: `Sample User`.

The XAML is otherwise as returned by the environment. The verdicts of the analysis are the same before and after this
replacement.

Each `.xaml` file has a `.json` file with the columns of its `workflow` record (mode, scope, run as, trigger columns, stages,
state, `asyncautodelete`) and its run count over 90 days at the time of the export (`null` for the real-time workflow,
which creates no system job). They are used by the analysis tests (`tests/Xrm.Workflow.Core.Tests/Analysis`).

| File | Mode | Trigger | Covers |
| --- | --- | --- | --- |
| `wmref-01-account-create-follow-up-task` | Background | Create | Create record |
| `wmref-02-account-phone-change-update-self` | Background | Update (telephone1) | Update of the primary record |
| `wmref-05-account-industry-assign` | Background, draft | Create | Assign to a user (made in the designer) |
| `wmref-06-account-fax-deactivate` | Background | Update (fax) | Change status |
| `wmref-07-account-credit-hold-categorize` | Background | Create, Update (creditonhold) | If / Otherwise |
| `wmref-09-account-contact-welcome-email` | Background | Update (primarycontactid) | Send e-mail |
| `wmref-10-account-e-mail-template-email` | Background, draft | Create | Send e-mail from a template (made in the designer) |
| `wmref-11-account-create-timed-waits` | Background | Create | Wait for a duration, wait until a date |
| `wmref-12-account-create-wait-for-credit-hold` | Background | Create | Wait condition |
| `wmref-13a-account-child-owner-review-task` | Background | Child workflow only | Child workflow |
| `wmref-13b-account-website-start-child` | Background | Update (websiteurl) | Start child workflow (WMREF-13a) |
| `wmref-14-account-name-stop-workflow` | Background | Update (name) | Stop workflow |
| `wmref-15-account-real-time-renamed` | Real-time | Update (name) | Real-time workflow |
| `wmref-18-account-on-demand-verify` | Background | On demand only | On-demand workflow |
