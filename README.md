# Mira | VGP338 Final Project

Mira is a small conversational companion app prototype built in Unity, designed to remember things about the user, keep track of their commitments, and follow up with them over time.

The idea behind Mira was to explore what a personal assistant could feel like if remembering and following up on previous conversations were a central part of its functionality. Rather than manually creating a to-do list, the user can simply talk about what they plan on doing, and Mira will try to keep track of it.

This project was developed agentically using ChatGPT, with Gemini powering the conversations within the app itself.

## Features

- Natural conversations with Mira, including contextual follow-up questions.
- Memory of personal information, preferences, tasks and commitments across separate conversations.
- The ability to correct previously given information without losing its history.
- Task scheduling, completion and overdue commitments.
- Proactive check-ins based on what Mira remembers.
- Simulated time progression to test conversations across multiple days.
- A memory inspector that displays stored memories, events and retrieval traces.

## The App

Mira is split into three main pages:

- **Chat:** The main way of interacting with Mira, where the user can talk about their plans, give updates or ask about things from previous conversations.
- **Tasks:** An overview of the user's commitments, their deadlines and whether they've been completed or are still outstanding.
- **Memory:** A closer look at what Mira actually remembers, where that information came from, and how it has changed over time.

Time can be advanced manually, allowing the user to simulate closing the app and returning to it later in the day, or even several days later.

<img width="230" height="405" alt="Screenshot 2026-12-15 133628" src="https://github.com/user-attachments/assets/00f812d7-2c2c-4901-8b8f-95eee47e9c9c" />
<img width="230" height="405" alt="Screenshot 2026-12-15 133639" src="https://github.com/user-attachments/assets/50de4fb7-3e78-4d55-9396-038d4e0cd93c" />
<img width="230" height="405" alt="Screenshot 2026-12-15 133739" src="https://github.com/user-attachments/assets/0bdf21df-3e45-4de6-a7f5-e10c19df1782" />
<img width="230" height="405" alt="Screenshot 2026-12-15 133322" src="https://github.com/user-attachments/assets/2f2147d2-df74-4ad2-a9b2-c62da1103b8b" />

## Implementation

- Gemini is used to handle conversations and interpret information given by the user, such as identifying new tasks, personal facts, corrections and completion reports.
- Rather than relying entirely on the LLM's conversation history, memories are stored independently through a C# memory system. Each memory has an ID, a source event and a history of changes.
- The memory system also handles task deadlines and determines whether commitments have been completed on time or have become overdue.
- When starting a new conversation, relevant memories are retrieved and provided to Mira, allowing her to bring up previous commitments without the user having to mention them again.
- When asked to recall specific information, the system can retrieve it directly from its stored records, including returning an unknown response if that information was never recorded.

## Running the Project

1. Clone or download the repository and open the project using Unity 6.6 (6000.6.7f1).
2. Open the `Mira` scene located in `Assets/Scenes`.
3. Enter Play Mode. A portrait Game view is recommended.
4. Open **AI settings** and enter a Gemini API key.
5. Click **Connect / test Gemini**, then select **Back** and **Open app** once connected.

A Gemini API key can be obtained through [Google AI Studio](https://aistudio.google.com/apikey). The project uses `gemini-3.1-flash-lite` by default.

The API key is not stored in the project and needs to be entered again when restarting Play Mode. An offline mode is also available for testing the core memory functionality without Gemini. In Gemini mode, conversation text and memory context are sent to Google's API, so use fictional test data.

## Testing the Memory System

A simple way to test Mira is to introduce yourself, make a commitment for later in the day, close the app and advance time beyond the deadline.

Upon reopening the app, Mira can recall the commitment and follow up on whether it was completed. Previously given information can also be corrected and recalled again in a later conversation.

A sample conversation from an actual playthrough, including a missed commitment, corrected information and a question about something never mentioned, can be found below:

- [Conversation Transcript](Evidence/Transcript.txt)
- [Memory and Event Traces](Evidence/MemoryTrace.md)

To record another playthrough, use **Export transcript + evidence** on the Memory page. The export location is shown in the Unity Console. The underlying memory system can also be checked through **Mira > Run Memory Checks** in the Unity editor.

## Limitations

Mira is primarily a prototype for exploring conversational memory rather than a fully functional personal assistant. Time is simulated, task completion is reported by the user, and memories persist throughout a playthrough rather than between restarts of Play Mode.

There are also occasional limitations in how the LLM interprets more ambiguous messages, particularly when distinguishing between intentions and completed actions. Completion times reflect when the user reported completing a task.

## Tools Used

- Unity / C# (built-in IMGUI and UnityWebRequest)
- [Google Gemini API](https://ai.google.dev/gemini-api/docs) (pretrained model; no custom training)
- ChatGPT (Agentic Development)

No third-party art assets or training datasets are used.
