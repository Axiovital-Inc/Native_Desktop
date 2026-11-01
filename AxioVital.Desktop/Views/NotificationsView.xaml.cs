using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AxioVital.Desktop.Views;

/// <summary>
/// Pixel-accurate replica of the Apple Mail notification hub matching Image 1.
/// </summary>
public sealed partial class NotificationsView : UserControl
{
    private readonly List<NotificationItemModel> _allNotifications = new();
    private NotificationItemModel? _currentSelectedNotification;
    private Border? _currentSelectedCardBorder;
    private Border? _currentSelectedMailboxBorder;
    private string _activeMailbox = "All Inboxes";
    private string _searchFilter = string.Empty;

    public NotificationsView()
    {
        this.InitializeComponent();
        InitializeExactImage1Data();
        _currentSelectedMailboxBorder = MailboxAllInboxesBorder;
        PopulateMessageList();

        this.IsTabStop = true;
        this.KeyDown += OnNotificationsKeyDown;

        // Default open message in Reading Pane is Udemy (matching Image 1)
        var udemyMsg = CreateUdemyDefaultMessage();
        DisplayNotificationDetail(udemyMsg);
    }

    private NotificationItemModel CreateUdemyDefaultMessage()
    {
        return new NotificationItemModel
        {
            Id = "udemy-01",
            Sender = "Udemy",
            SenderInitial = "U",
            AvatarBgHex = "#DBEAFE",
            AvatarTextHex = "#1D4ED8",
            Subject = "Udemy Login: Here's the 6-digit verification code you requested",
            Category = "Inbox - Google",
            DateDisplay = "8 January 2026 at 7:12 PM",
            ShortDate = "8 Jan",
            Snippet = "Hi Abhay, Use the code below to log in to your Udemy account. 612640 This code expires in 15 minutes. Didn't request this code? Contact us.",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = false,
            IsFlagged = true,
            TagPill = "Time-Sensitive Update",
            TagPillBgHex = "#F5F3FF",
            TagPillFgHex = "#6D28D9",
            BrandTitle = "ûdemy",
            Greeting = "Hi Abhay,",
            Instruction = "Use the code below to log in to your Udemy account.",
            CodeOrHighlight = "612640",
            HasCodeBox = true,
            ExpirationNotice = "This code expires in 15 minutes.",
            FooterText = "Delivered by Udemy 600 Harrison Street, 3rd Floor, San Francisco, CA 94107."
        };
    }

    private void InitializeExactImage1Data()
    {
        _allNotifications.Clear();

        // 1. Google (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-01",
            Sender = "Google",
            SenderInitial = "G",
            AvatarBgHex = "#FEF3C7",
            AvatarTextHex = "#B45309",
            Subject = "Security alert for 25am1ab4@mitsgwl.ac.in",
            Category = "Inbox - Google",
            DateDisplay = "24 October 2026 at 4:32 PM",
            ShortDate = "24/10/26",
            Snippet = "This is a copy of a security alert sent to 25am1ab4@mitsgwl.ac.in. abhaygupta26nov11@gmail.com is the recovery email for this account.",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Security Alert",
            TagPillBgHex = "#FEF2F2",
            TagPillFgHex = "#DC2626",
            BrandTitle = "Google",
            Greeting = "Security alert",
            Instruction = "A new sign-in was detected on Windows device in Gwalior, Madhya Pradesh. If this was you, no action is needed.",
            CodeOrHighlight = "Windows Sign-In Detected",
            HasCodeBox = false,
            ExpirationNotice = "Review your Google account security settings.",
            FooterText = "You received this email because abhaygupta26nov11@gmail.com is listed as recovery email for 25am1ab4@mitsgwl.ac.in."
        });

        // 2. Y Combinator (Read)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-02",
            Sender = "Y Combinator",
            SenderInitial = "Y",
            AvatarBgHex = "#FFEDD5",
            AvatarTextHex = "#EA580C",
            Subject = "Please Fill Out Your Y Combinator Application Founder Prof...",
            Category = "Inbox - Google",
            DateDisplay = "23 October 2026 at 11:15 AM",
            ShortDate = "23/10/26",
            Snippet = "Hello, You've been added to a Y Combinator Application by Somrajodh. Please use the URL below to enter your profile info...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = false,
            TagPill = "Application Update",
            TagPillBgHex = "#FFF7ED",
            TagPillFgHex = "#EA580C",
            BrandTitle = "Y Combinator",
            Greeting = "Hello Abhay,",
            Instruction = "You have been added to a Y Combinator Application. Please complete your founder profile questionnaire before the review cycle starts.",
            CodeOrHighlight = "BATCH W26 - FOUNDER PROFILE",
            HasCodeBox = false,
            ExpirationNotice = "Applications close soon. Complete your profile promptly.",
            FooterText = "Y Combinator, 335 Pioneer Way, Mountain View, CA 94041."
        });

        // 3. Splitwise (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-03",
            Sender = "Splitwise",
            SenderInitial = "S",
            AvatarBgHex = "#DCFCE7",
            AvatarTextHex = "#16A34A",
            Subject = "New login to your Splitwise account",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 8:40 PM",
            ShortDate = "22/10/26",
            Snippet = "New sign-in to your Splitwise account abhaygupta26nov11@gmail.com There was a new login to your...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Account Security",
            TagPillBgHex = "#F0FDF4",
            TagPillFgHex = "#16A34A",
            BrandTitle = "Splitwise",
            Greeting = "Hi Abhay,",
            Instruction = "There was a new sign-in to your Splitwise account from Chrome on Windows (India). If this was you, you can safely ignore this email.",
            CodeOrHighlight = "Chrome / Windows Sign-In",
            HasCodeBox = false,
            ExpirationNotice = "If you did not sign in, change your password immediately.",
            FooterText = "Splitwise, Inc. 150 Chestnut St, Providence, RI 02903."
        });

        // 4. Meta (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-04",
            Sender = "Meta",
            SenderInitial = "M",
            AvatarBgHex = "#DBEAFE",
            AvatarTextHex = "#1D4ED8",
            Subject = "Your Meta account security code",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 6:15 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi Abhay, Your security code is: 83087606 To help us confirm your identity, we need to verify your email address. Paste this c...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Security Code",
            TagPillBgHex = "#EFF6FF",
            TagPillFgHex = "#1D4ED8",
            BrandTitle = "Meta",
            Greeting = "Hi Abhay,",
            Instruction = "Your security code is below. To help us confirm your identity, verify your email address by pasting this code into the prompt:",
            CodeOrHighlight = "83087606",
            HasCodeBox = true,
            ExpirationNotice = "This code expires in 10 minutes. Never share this code with anyone.",
            FooterText = "Meta Platforms, Inc., 1 Hacker Way, Menlo Park, CA 94025."
        });

        // 5. Instagram (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-05",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "Did you just remove an account from your Accounts Center?",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 5:04 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi mr.abhay_26, This is to let you know that a WhatsApp account was removed from the same Accounts Center as Abhay Gupta (...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Accounts Center",
            TagPillBgHex = "#FDF2F8",
            TagPillFgHex = "#DB2777",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "This is to let you know that a WhatsApp account was disconnected from your Accounts Center.",
            CodeOrHighlight = "Accounts Center Update",
            HasCodeBox = false,
            ExpirationNotice = "Review your linked accounts anytime in Instagram settings.",
            FooterText = "Instagram · Meta, 1601 Willow Rd, Menlo Park, CA 94025."
        });

        // 6. Instagram (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-06",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "Two-factor authentication is on",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 4:10 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi mr.abhay_26, You turned on two-factor authentication for your Instagram profile. This means we'll text you a security code to...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "2FA Active",
            TagPillBgHex = "#F0FDF4",
            TagPillFgHex = "#16A34A",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "Two-factor authentication is now enabled on your Instagram account.",
            CodeOrHighlight = "2FA ACTIVATED",
            HasCodeBox = false,
            ExpirationNotice = "Store your backup recovery codes safely.",
            FooterText = "Instagram · Meta, Menlo Park, CA."
        });

        // 7. Instagram (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-07",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "Two-factor authentication is off",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 3:55 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi mr.abhay_26, You turned off two-factor authentication for your Instagram account. This means you won't need to enter a...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Security Notice",
            TagPillBgHex = "#FEF2F2",
            TagPillFgHex = "#DC2626",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "Two-factor authentication was turned off. We recommend keeping 2FA active to protect your account.",
            CodeOrHighlight = "2FA DISABLED",
            HasCodeBox = false,
            ExpirationNotice = "If you did not do this, secure your account immediately.",
            FooterText = "Instagram · Meta, Menlo Park, CA."
        });

        // 8. Meta (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-08",
            Sender = "Meta",
            SenderInitial = "M",
            AvatarBgHex = "#DBEAFE",
            AvatarTextHex = "#1D4ED8",
            Subject = "Did you just change your password?",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 2:30 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi Abhay, This is to let you know that the password for your Meta Account was just changed. About this change October 22, 202...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Password Changed",
            TagPillBgHex = "#EFF6FF",
            TagPillFgHex = "#1D4ED8",
            BrandTitle = "Meta",
            Greeting = "Hi Abhay,",
            Instruction = "The password for your Meta Account was changed on October 22, 2026 at 2:30 PM.",
            CodeOrHighlight = "Password Update Confirmed",
            HasCodeBox = false,
            ExpirationNotice = "If you made this change, you can safely ignore this notification.",
            FooterText = "Meta Platforms, Inc., 1 Hacker Way, Menlo Park, CA."
        });

        // 9. Meta (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-09",
            Sender = "Meta",
            SenderInitial = "M",
            AvatarBgHex = "#DBEAFE",
            AvatarTextHex = "#1D4ED8",
            Subject = "Create a password for your Meta account",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 1:12 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi Abhay, You need to create a password for your Meta account. Enter the following confirmation code to continue: JTQ3LLYX T...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Security Code",
            TagPillBgHex = "#EFF6FF",
            TagPillFgHex = "#1D4ED8",
            BrandTitle = "Meta",
            Greeting = "Hi Abhay,",
            Instruction = "Enter the following confirmation code to continue setting up your password:",
            CodeOrHighlight = "JTQ3LLYX",
            HasCodeBox = true,
            ExpirationNotice = "This code expires in 15 minutes.",
            FooterText = "Meta Platforms, Inc., Menlo Park, CA."
        });

        // 10. Instagram (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-10",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "Two-factor authentication is on",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 12:55 PM",
            ShortDate = "22/10/26",
            Snippet = "Hi mr.abhay_26, You turned on two-factor authentication for your Instagram profile. This means we'll text you a security code to...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "2FA Active",
            TagPillBgHex = "#F0FDF4",
            TagPillFgHex = "#16A34A",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "Two-factor authentication is active on your Instagram profile.",
            CodeOrHighlight = "2FA ON",
            HasCodeBox = false,
            ExpirationNotice = "Keep your security codes safe.",
            FooterText = "Instagram · Meta, Menlo Park, CA."
        });

        // 11. Instagram (Unread)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-11",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "Your Instagram password has been changed",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 12:45 PM",
            ShortDate = "22/10/26",
            Snippet = "This is a confirmation that the password for your Instagram account mr.abhay_26 has just been changed. If you didn't chan...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = true,
            TagPill = "Password Update",
            TagPillBgHex = "#FDF2F8",
            TagPillFgHex = "#DB2777",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "The password for your Instagram account has been updated.",
            CodeOrHighlight = "Password Changed",
            HasCodeBox = false,
            ExpirationNotice = "If you didn't request this change, reset your password immediately.",
            FooterText = "Instagram · Meta, Menlo Park, CA."
        });

        // 12. Instagram (Read)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-12",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "New login to Instagram from vivo 1917",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 11:20 AM",
            ShortDate = "22/10/26",
            Snippet = "We noticed a new login, mr.abhay_26 We noticed a login from a device you don't usually use. vivo 1917 · Instagram · Gwalior, In...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = false,
            TagPill = "Device Login",
            TagPillBgHex = "#FDF2F8",
            TagPillFgHex = "#DB2777",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "We detected a login from a new device: vivo 1917 in Gwalior, India.",
            CodeOrHighlight = "vivo 1917 · Gwalior",
            HasCodeBox = false,
            ExpirationNotice = "If this was you, you can safely disregard this message.",
            FooterText = "Instagram · Meta, Menlo Park, CA."
        });

        // 13. Instagram (Read)
        _allNotifications.Add(new NotificationItemModel
        {
            Id = "msg-13",
            Sender = "Instagram",
            SenderInitial = "I",
            AvatarBgHex = "#FCE7F3",
            AvatarTextHex = "#DB2777",
            Subject = "Reset your password",
            Category = "Inbox - Google",
            DateDisplay = "22 October 2026 at 10:05 AM",
            ShortDate = "22/10/26",
            Snippet = "Hi mr.abhay_26, We got a request to reset your password. If you made this request, please click the link below to set a new one...",
            Recipient = "abhaygupta26nov11@gmail.com",
            IsUnread = false,
            TagPill = "Password Reset",
            TagPillBgHex = "#FDF2F8",
            TagPillFgHex = "#DB2777",
            BrandTitle = "Instagram",
            Greeting = "Hi mr.abhay_26,",
            Instruction = "We received a request to reset the password for your account. Click the button below to choose a new password.",
            CodeOrHighlight = "RESET PASSWORD",
            HasCodeBox = false,
            ExpirationNotice = "This link is valid for 24 hours.",
            FooterText = "Instagram · Meta, Menlo Park, CA."
        });
    }

    private void PopulateMessageList()
    {
        if (MessageItemsStackPanel == null) return;
        MessageItemsStackPanel.Children.Clear();

        var query = _allNotifications.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(_searchFilter))
        {
            query = query.Where(n =>
                n.Sender.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                n.Subject.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) ||
                n.Snippet.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var item in query)
        {
            var card = CreateNotificationCard(item);
            MessageItemsStackPanel.Children.Add(card);

            if (_currentSelectedNotification != null && _currentSelectedNotification.Id == item.Id)
            {
                HighlightCard(card, true);
                _currentSelectedCardBorder = card;
            }
        }
    }

    private Border CreateNotificationCard(NotificationItemModel item)
    {
        var card = new Border
        {
            Background = new SolidColorBrush(Colors.Transparent),
            BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 238, 238, 242)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(0),
            Tag = item
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) }); // Unread dot
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Content

        // Unread Blue Dot ● (Apple Vibrant Blue)
        var dot = new Ellipse
        {
            Width = 7,
            Height = 7,
            Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 0, 122, 255)),
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(2, 5, 0, 0),
            Visibility = item.IsUnread ? Visibility.Visible : Visibility.Collapsed
        };
        Grid.SetColumn(dot, 0);
        grid.Children.Add(dot);

        // Content
        var contentStack = new StackPanel { Spacing = 2 };
        Grid.SetColumn(contentStack, 1);

        // Line 1: Sender (Bold) + Date + Curved arrow glyph
        var line1 = new Grid();
        line1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        line1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var senderTb = new TextBlock
        {
            Text = item.Sender,
            FontSize = 13,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 24, 39)),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(senderTb, 0);
        line1.Children.Add(senderTb);

        // Date and curved reply glyph
        var metaStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        var metaTb = new TextBlock
        {
            Text = $"{item.Category}   {item.ShortDate}",
            FontSize = 11,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 142, 142, 147)),
            VerticalAlignment = VerticalAlignment.Center
        };
        metaStack.Children.Add(metaTb);

        // Small curved reply arrow icon from Image 1
        var replyIcon = new FontIcon
        {
            Glyph = "\uE7A4",
            FontSize = 9,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 142, 142, 147)),
            VerticalAlignment = VerticalAlignment.Center
        };
        metaStack.Children.Add(replyIcon);

        Grid.SetColumn(metaStack, 1);
        line1.Children.Add(metaStack);

        contentStack.Children.Add(line1);

        // Line 2: Subject
        var subjectTb = new TextBlock
        {
            Text = item.Subject,
            FontSize = 12,
            FontWeight = item.IsUnread ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 29, 29, 31)),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 1, 0, 1)
        };
        contentStack.Children.Add(subjectTb);

        // Line 3: Snippet
        var snippetTb = new TextBlock
        {
            Text = item.Snippet,
            FontSize = 11,
            Foreground = new SolidColorBrush(ColorHelper.FromArgb(255, 110, 110, 115)),
            TextWrapping = TextWrapping.Wrap,
            MaxLines = 2,
            TextTrimming = TextTrimming.CharacterEllipsis,
            LineHeight = 15
        };
        contentStack.Children.Add(snippetTb);

        grid.Children.Add(contentStack);
        card.Child = grid;

        // Hover & Click interactions
        card.PointerEntered += (s, e) =>
        {
            if (card != _currentSelectedCardBorder)
            {
                card.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 248, 250, 252));
            }
        };

        card.PointerExited += (s, e) =>
        {
            if (card != _currentSelectedCardBorder)
            {
                card.Background = new SolidColorBrush(Colors.Transparent);
            }
        };

        card.PointerPressed += (s, e) =>
        {
            SelectNotification(item, card);
        };

        return card;
    }

    private void SelectNotification(NotificationItemModel item, Border? card = null)
    {
        _currentSelectedNotification = item;

        if (item.IsUnread)
        {
            item.IsUnread = false;
            if (card?.Child is Grid g && g.Children.Count > 0 && g.Children[0] is Ellipse dot)
            {
                dot.Visibility = Visibility.Collapsed;
            }
        }

        if (_currentSelectedCardBorder != null)
        {
            HighlightCard(_currentSelectedCardBorder, false);
        }

        if (card != null)
        {
            _currentSelectedCardBorder = card;
            HighlightCard(_currentSelectedCardBorder, true);
        }

        DisplayNotificationDetail(item);
    }

    private void HighlightCard(Border card, bool isSelected)
    {
        if (isSelected)
        {
            card.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 235, 243, 252));
            card.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 186, 215, 248));
            card.BorderThickness = new Thickness(1);
        }
        else
        {
            card.Background = new SolidColorBrush(Colors.Transparent);
            card.BorderBrush = new SolidColorBrush(ColorHelper.FromArgb(255, 241, 245, 249));
            card.BorderThickness = new Thickness(0, 0, 0, 1);
        }
    }

    private void DisplayNotificationDetail(NotificationItemModel item)
    {
        if (DetailAvatarBorder != null)
        {
            DetailAvatarBorder.Background = new SolidColorBrush(ParseColor(item.AvatarBgHex));
        }
        if (DetailAvatarText != null)
        {
            DetailAvatarText.Text = item.SenderInitial;
            DetailAvatarText.Foreground = new SolidColorBrush(ParseColor(item.AvatarTextHex));
        }

        if (DetailSenderText != null) DetailSenderText.Text = item.Sender;
        if (DetailSubjectText != null) DetailSubjectText.Text = item.Subject;
        if (DetailRecipientText != null) DetailRecipientText.Text = $"To: {item.Recipient}";
        if (DetailCategoryText != null) DetailCategoryText.Text = item.Category;
        if (DetailDateText != null) DetailDateText.Text = item.DateDisplay;

        if (DetailTagPill != null)
        {
            DetailTagPill.Background = new SolidColorBrush(ParseColor(item.TagPillBgHex));
            DetailTagPill.BorderBrush = new SolidColorBrush(ParseColor(item.TagPillFgHex));
        }
        if (DetailTagText != null)
        {
            DetailTagText.Text = item.TagPill;
            DetailTagText.Foreground = new SolidColorBrush(ParseColor(item.TagPillFgHex));
        }
        if (DetailTagIcon != null)
        {
            DetailTagIcon.Foreground = new SolidColorBrush(ParseColor(item.TagPillFgHex));
        }

        if (BodyBrandTitle != null) BodyBrandTitle.Text = item.BrandTitle;
        if (BodyGreetingText != null) BodyGreetingText.Text = item.Greeting;
        if (BodyMainInstruction != null) BodyMainInstruction.Text = item.Instruction;

        if (BodyCodeBox != null)
        {
            BodyCodeBox.Visibility = item.HasCodeBox ? Visibility.Visible : Visibility.Collapsed;
        }
        if (BodyCodeValue != null)
        {
            BodyCodeValue.Text = item.CodeOrHighlight;
        }

        if (BodyExpirationText != null) BodyExpirationText.Text = item.ExpirationNotice;
        if (BodyFooterNotice != null) BodyFooterNotice.Text = item.FooterText;
    }

    private Windows.UI.Color ParseColor(string hex)
    {
        try
        {
            hex = hex.Replace("#", "");
            if (hex.Length == 6)
            {
                byte r = Convert.ToByte(hex.Substring(0, 2), 16);
                byte g = Convert.ToByte(hex.Substring(2, 2), 16);
                byte b = Convert.ToByte(hex.Substring(4, 2), 16);
                return ColorHelper.FromArgb(255, r, g, b);
            }
        }
        catch { }
        return Colors.SlateGray;
    }

    private void OnMailboxItemPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is Border border)
        {
            if (_currentSelectedMailboxBorder != null)
            {
                _currentSelectedMailboxBorder.Background = new SolidColorBrush(Colors.Transparent);
            }

            _currentSelectedMailboxBorder = border;
            border.Background = new SolidColorBrush(ColorHelper.FromArgb(255, 230, 242, 250));
            _activeMailbox = border.Tag?.ToString() ?? "All Inboxes";
            PopulateMessageList();
        }
    }

    private void OnNotificationsKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    public event EventHandler? CloseRequested;
}

/// <summary>
/// Data model for notification and email messages matching Image 1.
/// </summary>
public class NotificationItemModel
{
    public string Id { get; set; } = string.Empty;
    public string Sender { get; set; } = string.Empty;
    public string SenderInitial { get; set; } = string.Empty;
    public string AvatarBgHex { get; set; } = "#DBEAFE";
    public string AvatarTextHex { get; set; } = "#1D4ED8";
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string DateDisplay { get; set; } = string.Empty;
    public string ShortDate { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public bool IsUnread { get; set; } = true;
    public bool IsFlagged { get; set; } = false;
    public string TagPill { get; set; } = string.Empty;
    public string TagPillBgHex { get; set; } = "#F5F3FF";
    public string TagPillFgHex { get; set; } = "#6D28D9";
    public string BrandTitle { get; set; } = string.Empty;
    public string Greeting { get; set; } = string.Empty;
    public string Instruction { get; set; } = string.Empty;
    public string CodeOrHighlight { get; set; } = string.Empty;
    public bool HasCodeBox { get; set; } = false;
    public string ExpirationNotice { get; set; } = string.Empty;
    public string FooterText { get; set; } = string.Empty;
    public string MailboxCategory { get; set; } = "All Inboxes";
}

