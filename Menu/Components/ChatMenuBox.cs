using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Menu;
using Menu.Remix.MixedUI;
using RainMeadow.OnlineUIComponents.Chat;
using UnityEngine;

namespace RainMeadow.UI.Components
{
    public class ChatMenuBox : RectangularMenuObject //call ChatLogManager.MessageReceived +/-= OnMessageReceived somewhere in mainprocess
    {
        public bool Active => menu.Active;
        public ChatMenuBox(Menu.Menu menu, MenuObject owner, Vector2 pos, Vector2 size) : base(menu, owner, pos, size)
        {
            roundedRect = new(menu, this, Vector2.zero, this.size, true) { fillAlpha = 0.3f };
            chatTypingBox = new(menu, this, "", new(10, 10), new(this.size.x - 30, 30), true);
            //chatTypingBox = new(menu, this, "", new(10, 10), new(this.size.x - 30, 30));
            chatTypingBox.OnTextSubmit += () =>
            {
                if (messageScroller != null) messageScroller.DownScrollOffset = messageScroller.MaxDownScroll;
            };
            float posYOffset = chatTypingBox.size.y + 10;
            messageScroller = new(
                menu, 
                this, 
                new(chatTypingBox.pos.x, chatTypingBox.pos.y + posYOffset), 
                new(chatTypingBox.size.x, this.size.y - chatTypingBox.size.y - chatTypingBox.pos.y - 10), 
                true, 
                new(-5, -posYOffset), 
                posYOffset - 25
                )
            {
                sliderDefaultIsDown = true,
                buttonHeight = 20,
                buttonSpacing = 3,
            };
            menu.MutualHorizontalButtonBind(chatTypingBox, messageScroller.scrollSlider);
            subObjects.AddRange([roundedRect, chatTypingBox, messageScroller]);
        }
        public AlignedMenuLabel GetMessageLabel(string? user, string stg, bool isSystemMessage, bool withUser, Vector2 pos, Vector2 size)
        {
            if (isSystemMessage)
            {
                AlignedMenuLabel systemMessageLabel = new(menu, messageScroller, stg, pos, size, false)
                { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
                systemMessageLabel.label.alignment = FLabelAlignment.Left;
                systemMessageLabel.label.color = ChatLogManager.defaultSystemColor;
                return systemMessageLabel;
            }
            if (withUser)
            {
                UsernameMenuLabel userLabel = new(menu, messageScroller, user!, pos, size, false)
                { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
                userLabel.label.alignment = FLabelAlignment.Left;
                userLabel.label.color = ChatLogManager.GetDisplayPlayerColor(user!, MenuColorEffect.rgbMediumGrey);


                AlignedMenuLabel messageWithUserLabel = new(
                        menu, 
                        userLabel, 
                        $": {stg}", 
                        new(LabelTest.GetWidth(user) + 2 + (userLabel.Host ? 14 : 0), 0), 
                        userLabel.size, 
                        false
                        )
                { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
                messageWithUserLabel.label.alignment = FLabelAlignment.Left;
                userLabel.subObjects.Add(messageWithUserLabel);
                return userLabel;
            }
            AlignedMenuLabel messageLabel = new(menu, messageScroller, stg, pos, size, false)
            { labelPosAlignment = FLabelAlignment.Left, verticalLabelPosAlignment = OpLabel.LabelVAlignment.Bottom };
            messageLabel.label.alignment = FLabelAlignment.Left;
            return messageLabel;
        }
        public AlignedMenuLabel[] GetMessageLabels(OnlinePlayer? sender, string message, ChatMessageSenderType senderType)
        {
            List<AlignedMenuLabel> messageLabels = [];
            bool isSystemMessage = senderType is ChatMessageSenderType.System;
            float desiredXWidth = messageScroller.size.x - 5;
            Vector2 desiredSize = new(desiredXWidth, messageScroller.buttonHeight);

            
            bool host = !isSystemMessage && (sender! == OnlineManager.lobby?.owner!);
            List<string> splitMessages = [.. MenuHelpers.SmartSplitIntoFixedStrings(
                $"{message}", 
                desiredXWidth - (isSystemMessage ? 0 : LabelTest.GetWidth($"{sender!.id.GetPersonaName()}: ", false) + (host ? 14f : 0)), 
                1, 
                out string remainingMessage
                )];
            
            splitMessages.AddRange(MenuHelpers.SmartSplitIntoStrings(remainingMessage, desiredXWidth));
            
            for (int i = 0; i < splitMessages.Count; i++)
                messageLabels.Add(GetMessageLabel(
                    isSystemMessage ? "" : sender!.id.GetPersonaName(), 
                    splitMessages[i], isSystemMessage, i == 0, 
                    new(5, messageScroller.GetIdealPosWithScrollForButton(i + messageScroller.buttons.Count).y), 
                    desiredSize
                    ));
            return [.. messageLabels];
        }
        public void OnMessageReceived(ChatMessagePayload payload)
        {
            if (payload.SenderType is ChatMessageSenderType.User) 
            {
                if (OnlineManager.lobby?.gameMode?.mutedPlayers.Contains(payload.Sender!.id.name) is true or null) return;
                
                MatchmakingManager.currentInstance.FilterMessage(ref payload.Message);
                
                // If I have pings enabled, and was pinged by someone other than myself, play ping sound
                if (
                    RainMeadow.rainMeadowOptions.ChatPing.Value &&
                    !(payload.Sender.isMe) &&
                    ChatLogManager.IsMentioned(OnlineManager.mePlayer, payload.Message) 
                )
                    menu.manager.menuMic.PlaySound(RainMeadow.Ext_SoundID.RM_Slugcat_Call, 0, 1f, 0f);
            }
            
            
            bool setNewScrollPosToLatest = messageScroller.DownScrollOffset == messageScroller.MaxDownScroll;
            messageScroller.AddScrollObjects(GetMessageLabels(payload.Sender, payload.Message, payload.SenderType));
            if (setNewScrollPosToLatest) messageScroller.DownScrollOffset = messageScroller.MaxDownScroll;

        }

        public RoundedRect roundedRect;
        public ChatTextBox chatTypingBox;
        public ButtonScroller messageScroller;
    }
}
