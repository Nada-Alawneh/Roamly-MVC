# Phase 08 — Roamly AI assistant

| File | Responsibility |
| --- | --- |
| Roamly.Web/Services/AI/Providers/OllamaClient.cs | Connects to the Ollama chat API, sets the model and timeout, verifies the response format, and returns a typed result. |
| Roamly.Web/Services/AI/Data/RoleAiContext.cs | Reads authorized data into scoped projections for Traveler, Supplier, Agency, Local Host and Admin. The model receives the resulting facts. |
| Roamly.Web/Services/AI/Planning/TravelerAiPlanner.cs | Filters published services and packages by trip inputs and remaining capacity, shapes the model request, validates the day count, and returns server-generated offer links. |
| Roamly.Web/Services/AI/Data/TravelerLookupPlanner.cs | Chooses a named read-only lookup with validated search terms and an optional booking status. The server runs the lookup. |
| Roamly.Web/Services/AI/Chat/AssistantAnswers.cs | Turns the scoped facts into a short Arabic or English draft. |
| Roamly.Web/Controllers/AssistantController.cs | Applies Identity role, approval, record ownership, anti-forgery and request-rate checks. Serves the role workspace and the travel widget. |
| Roamly.Web/Controllers/TravelerJourneyController.cs | Keeps the guest draft, existing manual preview, and explicit traveler save action. |

The default server is `http://localhost:11434/` and the chat, planning and translation features use `gemma3:4b`. Override them with `Ollama__BaseUrl`, `Ollama__AssistantModel` and `Ollama__PlannerModel`. Development runs the model on the CPU (`Ollama:GpuLayers` is 0), so parallel questions queue and can reach the time limit. The local Ms Wand setup uses the same Ollama model. Roamly adopts its separation of provider, lookup and answer generation. The traveler widget passes the previous question as bounded context for follow-ups. The configuration is server-side. SQL access stays in the application; the model receives curated read-only facts and has no write operations. Users retain the existing manual forms and actions.

Traveler suggestions depend on published catalog data. The journey page links to official booking screens where availability and price are checked again. The assistant can suggest areas to search for hotels. Room availability and prices require confirmation by the agency.

Tested live model answers in Arabic and English for all five roles, rejected cross-role record access, verified real catalog links in an isolated database, and manually edited and saved a generated itinerary. The English and Arabic day-by-day drafts used live Ollama. The mobile travel widget returned a live model response. The Arabic manual planner was verified with the Ollama endpoint unavailable. The lookup revision was tested against a private itinerary owned by another account and an Arabic follow-up about the price of a published Petra package. Model quality was checked on the tested examples. Treat recommendations and drafts as material to review before use.
