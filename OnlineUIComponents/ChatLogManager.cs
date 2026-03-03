using System;
using System.Collections.Generic;
using System.Linq;
using RainMeadow.OnlineUIComponents.Chat;
using UnityEngine;

namespace RainMeadow
{
    /// <summary>
    /// Central manager for sending messages to the multiplayer chat.
    /// Also acts as a wrapper for backwards compatability from the old chat API to the new delegate-driven API.
    /// </summary>
    /// <example>
    /// Send a message from a player 'sender':
    /// <code>ChatLogManager.LogMessage(sender, message);</code>
    /// </example>
    public class ChatLogManager 
    {
        public static event Action<ChatMessagePayload>? MessageReceived;
        
        // HACK: put this somewhere better
        public static bool shownChatTutorial = false;
        // Shared dictionary for chats, reset each time a new lobby is entered
        private static Dictionary<string, UnityEngine.Color> colorDict = new();
        // UI, colour of system messages
        public static UnityEngine.Color defaultSystemColor = new(1f, 1f, 0.3333333f);
        
        /// <summary>
        /// Adds a message 'message' to the chat log buffer from a given player 'sender'
        /// </summary>
        /// <param name="sender">The online player to label the message from.</param>
        /// <param name="message">The message sent, as a string.</param>
        public static void LogMessage(OnlinePlayer sender, string message)
        {
            MessageReceived?.Invoke(ChatMessagePayload.CreateUser(sender, message));
        }
        
        /// <summary>
        /// Adds a message 'message' to the chat log buffer, labeled as sent from the system
        /// </summary>
        /// <param name="message">The message sent, as a string.</param>
        public static void LogSystemMessage(string message)
        {
            MessageReceived?.Invoke(ChatMessagePayload.CreateSystem(message));
        }

        /// <summary>
        /// Resets the cache of saved colors for each player
        /// </summary>
        public static void ResetPlayerColors()
        {
            colorDict.Clear();
        }

        /// <summary>
        /// Queries the player colors and populates the given dictionary
        /// </summary>
        public static void UpdatePlayerColors()
        {
            foreach (var playerAvatar in OnlineManager.lobby.playerAvatars.Select(kv => kv.Value))
            {
                if (playerAvatar.FindEntity(true) is OnlinePhysicalObject opo)
                {
                    if (!colorDict.ContainsKey(opo.owner.id.DisplayName) && opo.TryGetData<SlugcatCustomization>(out var customization))
                    {
                        colorDict.Add(opo.owner.id.DisplayName, customization.bodyColor);
                    }
                }
            }
        }

        /// <summary>
        /// Obtains a player's color from its name, with HSV adjustment
        /// </summary>
        public static UnityEngine.Color GetDisplayPlayerColor(string s, UnityEngine.Color colorIfNotFound = default)
        {
            float H = 0f;
            float S = 0f;
            float V = 0f;
            if (colorDict.TryGetValue(s, out var colorOrig))
            {
                UnityEngine.Color.RGBToHSV(colorOrig, out H, out S, out V);
                if (V < 0.8f) return UnityEngine.Color.HSVToRGB(H, S, 0.8f);
                return colorOrig;
            }
            return colorIfNotFound == default? Color.white : colorIfNotFound;
        }

        /// <summary>
        /// Checks if a persona name is mentioned in a given string. Ignores case differences.
        /// </summary>
        /// <param name="personaName">Name to check</param>
        /// <param name="message">String to check presence of name in</param>
        /// <returns>Whether the user is mentioned.</returns>
        public static bool IsMentioned(string personaName, string message)
        {
            return message.ToLower().Contains(personaName.ToLower());
        }

        /// <summary>
        /// Checks if an OnlinePlayer's persona name is mentioned in a given string. Ignores case differences.
        /// </summary>
        /// <param name="player">OnlinePlayer whose name to check</param>
        /// <param name="message">String to check presence of name in</param>
        /// <returns>Whether the user is mentioned.</returns>
        public static bool IsMentioned(OnlinePlayer player, string message) => IsMentioned(player.id.GetPersonaName(), message);
    }
}
