# Lost & Found App — AI-Powered Graduation Project

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Flutter](https://img.shields.io/badge/Flutter-Dart%203.6%2B-02569B?logo=flutter&logoColor=white)](https://flutter.dev/)
[![Python](https://img.shields.io/badge/Python-Flask%20%7C%20PyTorch-3776AB?logo=python&logoColor=white)](https://www.python.org/)
[![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/en-us/sql-server)

An AI-powered **Lost & Found** platform that connects people who have lost belongings with those who have found them. The system combines a **Flutter mobile application**, an **ASP.NET Core 8.0 REST API & SignalR hub**, and **four Python Flask AI/ML microservices** to verify uploads, detect objects, and rank potential matches using visual, textual, spatial, and temporal signals.

---

## Table of Contents

- [Key Features](#key-features)
- [System Architecture](#system-architecture)
- [AI & Matching Pipeline](#ai--matching-pipeline)
- [Project Structure](#project-structure)
- [Tech Stack](#tech-stack)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [1. Backend Setup (ASP.NET Core & SQL Server)](#1-backend-setup-aspnet-core--sql-server)
  - [2. AI / ML Microservices Setup (Flask)](#2-ai--ml-microservices-setup-flask)
  - [3. Mobile App Setup (Flutter)](#3-mobile-app-setup-flutter)
- [API Overview](#api-overview)
- [Configuration & Security Notes](#configuration--security-notes)

---

## Key Features

### Mobile Application (Flutter)
- **Authentication & Profile Management**: Register with a profile photo, JWT-based login, email OTP password reset (`forgot-password` / `verify-reset-code` / `reset-password`), password updates, and profile editing.
- **Lost & Found Reporting**:
  - 3-level hierarchical item categorization (`Category` → `SubCategory` → `SubSubCategory`) with custom entries, color selection, and custom descriptions.
  - Time window tracking (`LostStartDateTime`–`LostEndDateTime` for lost items; `FoundDateTime` for found items).
  - Interactive **Google Maps** multi-marker picker to pinpoint one or more possible locations.
  - Image picking and compression before upload.
- **Match Tracking & Notifications**: Real-time match status (`In Processing` / `Matched`), match percentage display, and local/in-app notifications when a high-confidence match is found.
- **Real-Time Chat (SignalR)**: 1-to-1 messaging over `/chatHub` supporting text, image attachments, and voice notes, along with typing indicators, delivery/read receipts, and chat history.

### Backend API (ASP.NET Core 8.0)
- **Security**: JWT Bearer authentication (including query-string token support for SignalR), `BCrypt` password hashing, and `AES-256-CBC` encryption for stored item descriptions and photo URLs (`EncryptionHelper`).
- **Rate Limiting**: IP/client rate limiting (`AspNetCoreRateLimit`) plus custom per-user/IP middleware (`UserRateLimitingMiddleware`).
- **Automated Description Generation**: Builds standardized item descriptions from category hierarchy, color, and custom notes (`DescriptionGeneratorService`).
- **Pipeline Orchestration & Persistence**: Coordinates the ML microservices, stores bounding boxes and similarity scores in SQL Server via Entity Framework Core, computes final match scores, and dispatches notifications.

---

## System Architecture

```mermaid
flowchart LR
    App["Flutter Mobile App<br/>(todolist/)"] <-->|REST + SignalR /chatHub<br/>Port 5000| API["ASP.NET Core 8.0 API<br/>(GPV3/GPV1/)"]
    API <--> DB[("SQL Server<br/>Entity Framework Core")]

    API -->|POST /process & /batch_process<br/>Port 5051| BLIP["BLIP + SBERT Service<br/>(blipapp.py)"]
    API -->|POST /detect_multiple_boxes<br/>Port 5050| DINO["GroundingDINO Service<br/>(deteapp.py)"]
    API -->|POST /match<br/>Port 5004| RESNET["ResNet-50 Visual Matcher<br/>(matchapp.py)"]
    API -->|POST /compare & /compare-description<br/>Port 5002| SIM["Spatiotemporal & Text Service<br/>(app.py)"]
```

---

## AI & Matching Pipeline

When a user submits an item, the system runs a multi-stage verification and matching workflow:

1. **Image–Description Verification (`blipapp.py` — Port `5051`)**
   - Uses **BLIP** (`blip-image-captioning-base`) to generate a caption from the uploaded photo and **Sentence-BERT** (`all-MiniLM-L6-v2`) to compute cosine similarity against `FinalDescription` (threshold `0.35`).
   - Rejects submissions whose photo does not match the description (`not_matched`) and runs cross-modal matching (`POST /batch_process`) between lost descriptions and found photos.

2. **Zero-Shot Object Detection (`deteapp.py` — Port `5050`)**
   - Uses **GroundingDINO** (`GroundingDINO_SwinB_cfg.py` / `IDEA-Research/grounding-dino-base`) prompted with the item's `FinalDescription` to locate the object and store merged bounding-box coordinates (`ItemBoundingBoxes`).

3. **Visual Feature Matching (`matchapp.py` — Port `5004`)**
   - Crops each detected bounding box and extracts embeddings using a pretrained **ResNet-50** backbone (`torchvision.models.resnet50`).
   - Computes cosine similarity between lost and found item crops (default threshold `0.3`).

4. **Spatiotemporal & Semantic Text Similarity (`app.py` — Port `5002`)**
   - **Location Similarity**: Computes the **Haversine distance** across all markers of both items (`< 0.2 km` → `1.0`, `< 1 km` → `0.8`, `< 5 km` → `0.6`, `< 10 km` → `0.4`, `< 20 km` → `0.2`).
   - **Time Similarity**: Evaluates whether `found_datetime` falls within or near `[lost_start_datetime, lost_end_datetime]` within a 15-day window (`1.0` inside the window, decaying over days `1`, `3`, `5`, `7`, `10`).
   - **Description Similarity**: Encodes item descriptions with **Sentence-BERT** (`paraphrase-MiniLM-L6-v2`) and computes cosine similarity.

5. **Final Match Scoring (`FinalMatchController.cs`)**
   - Pairs from the same user or with `TimeSimilarity == 0` or `LocationSimilarity == 0` receive a score of `0`.
   - **Equation Type 1** *(when a valid cropped image similarity score exists)*:
     $$\text{FinalScore} = 0.3463 \times S_{\text{image}} + 0.1537 \times S_{\text{description}} + 0.25 \times S_{\text{location}} + 0.25 \times S_{\text{time}}$$
     *(Notifies both users when $\text{FinalScore} \ge 0.60$)*
   - **Equation Type 2** *(when the lost item has no image, using BLIP cross-modal score)*:
     $$\text{FinalScore} = 0.3818 \times S_{\text{description}} + 0.1182 \times S_{\text{BLIP}} + 0.25 \times S_{\text{location}} + 0.25 \times S_{\text{time}}$$
     *(Notifies both users when $\text{FinalScore} \ge 0.55863$)*

---

## Project Structure

```text
Lost_and_Found_App_GP/
├── GPV3/                          # ASP.NET Core 8.0 Solution
│   ├── GPV1.sln
│   └── GPV1/
│       ├── Controllers/           # Auth, Item, Blip, Detection, Similarity, Matching, FinalMatch, Chat, Notification, Marker, Categories, Upload
│       ├── Filters/               # ValidationFilter, SwaggerFileOperationFilter
│       ├── Helpers/               # EncryptionHelper (AES-256-CBC)
│       ├── Hubs/                  # SignalR ChatHub
│       ├── Middleware/            # UserRateLimitingMiddleware
│       ├── Migrations/            # EF Core Migrations
│       ├── Models/                # Entities, DTOs, and LostAndFoundContext
│       ├── Services/              # DescriptionGeneratorService, EmailService, ItemMatchingRunner, MatchingService, CustomUserIdProvider
│       ├── Program.cs
│       └── appsettings.json
│
├── ML Project/                    # Python Flask AI/ML Microservices
│   ├── app.py                     # Spatiotemporal & text similarity service (Port 5002)
│   ├── similarity_model.py        # Haversine, time decay, and paraphrase-MiniLM-L6-v2 logic
│   ├── blipapp.py                 # Image-text verification & batch comparison service (Port 5051)
│   ├── BLIP2Model.py              # BLIP captioning + all-MiniLM-L6-v2 scoring
│   ├── deteapp.py                 # Object detection service (Port 5050)
│   ├── detetest.py                # GroundingDINO inference & box merging
│   ├── matchapp.py                # Visual crop matching service (Port 5004)
│   ├── matcher.py                 # ResNet-50 feature extraction & cosine similarity
│   └── models/                    # Local model checkpoints & configs (BLIP, MiniLM, GroundingDINO, OWL-ViT)
│
└── todolist/                      # Flutter Mobile Application
    ├── lib/
    │   ├── main.dart              # App entry point, routes & local notifications init
    │   ├── config.dart            # Backend base URL (AppConfig.ip)
    │   ├── Screens/               # Chat & Contacts screens
    │   ├── Services/              # SignalR ChatService & file upload service
    │   ├── models/                # MessageType enum & data models
    │   └── *.dart                 # Auth pages, HomeScreen, AddItemScreen, EditItem, MapPage, NotificationsScreen, Profile
    ├── assets/images/
    └── pubspec.yaml
```

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Mobile** | Flutter, Dart (`^3.6.1`), `google_maps_flutter`, `geolocator`, `signalr_core`, `flutter_local_notifications`, `image_picker`, `flutter_image_compress`, `audioplayers`, `http` / `dio` |
| **Backend** | ASP.NET Core 8.0, Entity Framework Core 9.0.4, SQL Server, SignalR, JWT Bearer Auth, `BCrypt.Net-Next`, `MailKit`, `AspNetCoreRateLimit`, Swagger |
| **AI / ML** | Python, Flask, PyTorch, Torchvision (`ResNet-50`), HuggingFace `transformers` (`BLIP`), `sentence-transformers` (`all-MiniLM-L6-v2`, `paraphrase-MiniLM-L6-v2`), `GroundingDINO`, OpenCV, scikit-learn |

---

## Getting Started

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server) (or SQL Server LocalDB)
- [Python 3.10+](https://www.python.org/downloads/) (with CUDA optional for GPU acceleration)
- [Flutter SDK](https://docs.flutter.dev/get-started/install) (Dart `^3.6.1`) & Android Studio / VS Code
- A **Google Maps API Key** (configured in the Android/iOS manifests for `google_maps_flutter`)

---

### 1. Backend Setup (ASP.NET Core & SQL Server)

1. Navigate to the backend project folder:
   ```bash
   cd GPV3/GPV1
   ```
2. Update `appsettings.json` (or use `dotnet user-secrets` / `appsettings.Development.json`) with your own SQL Server connection string, JWT secret, AES encryption key/IV, and SMTP credentials:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=LostAndFoundDB;Integrated Security=True;TrustServerCertificate=True;"
     },
     "Jwt": {
       "SecretKey": "<YOUR_JWT_SECRET_KEY>",
       "Issuer": "LostAndFoundAppUApp",
       "Audience": "LostAndFoundAppUsers"
     },
     "EmailSettings": {
       "SmtpHost": "smtp.gmail.com",
       "SmtpPort": "587",
       "SmtpUser": "<YOUR_SMTP_EMAIL>",
       "SmtpPass": "<YOUR_SMTP_APP_PASSWORD>"
     },
     "Encryption": {
       "Key": "<32_CHAR_AES_KEY>",
       "IV": "<16_CHAR_AES_IV>"
     }
   }
   ```
3. Apply Entity Framework Core migrations and run the API:
   ```bash
   dotnet restore
   dotnet ef database update
   dotnet run
   ```
   The API listens on `http://0.0.0.0:5000` (Swagger UI is enabled in `Development` mode at `/swagger`).

---

### 2. AI / ML Microservices Setup (Flask)

1. Navigate to the ML directory and create/activate a virtual environment:
   ```bash
   cd "ML Project"
   python -m venv myenv
   # Windows:
   myenv\Scripts\activate
   # Linux/macOS:
   source myenv/bin/activate
   ```
2. Install dependencies:
   ```bash
   pip install flask torch torchvision transformers sentence-transformers pillow opencv-python numpy scikit-learn requests
   ```
   *(Ensure `groundingdino` and the local model weights/configs under `ML Project/models/` are installed and referenced properly.)*
3. Update the hardcoded local model paths in `BLIP2Model.py` (`blip_path`) and `detetest.py` (`model_config_path`, `model_checkpoint_path`) to match your local `ML Project/models/` directory.
4. Start each Flask microservice in a separate terminal:
   ```bash
   python app.py       # Spatiotemporal & text similarity (Port 5002)
   python matchapp.py  # ResNet-50 visual matcher (Port 5004)
   python deteapp.py   # GroundingDINO object detector (Port 5050)
   python blipapp.py   # BLIP + SBERT caption verifier (Port 5051)
   ```

---

### 3. Mobile App Setup (Flutter)

1. Navigate to the Flutter project directory:
   ```bash
   cd todolist
   ```
2. Update the backend host IP in `lib/config.dart` so physical devices/emulators can reach your backend server on port `5000`:
   ```dart
   class AppConfig {
     static const String ip = "http://<YOUR_LOCAL_IP>:5000";
   }
   ```
3. Install dependencies and run the app:
   ```bash
   flutter pub get
   flutter run
   ```

---

## API Overview

| Controller | Base Route | Purpose |
| :--- | :--- | :--- |
| `AuthController` | `/Auth` | Registration, login, profile CRUD, email OTP password reset |
| `ItemController` | `/api/items` | Create, list, view, and delete Lost/Found items |
| `CategoriesController` | `/api/Categories` | Fetch categories, subcategories, and sub-subcategories |
| `MarkerController` | `/api/markers` | Bulk save map coordinates for items |
| `BlipController` | `/api/Blip` | Image-to-description verification & batch comparison |
| `DetectionController` | `/api/Detection` | Trigger GroundingDINO bounding-box extraction |
| `MatchingController` | `/api/Matching` | Trigger ResNet-50 cropped-object visual matching |
| `SimilarityController` | `/api/Similarity` | Compute location, time, and description similarity |
| `FinalMatchController` | `/api/FinalMatch` | Bulk-calculate weighted final scores & manage notifications |
| `NotificationController` | `/api/notifications` | Retrieve and mark user notifications as read |
| `ChatController` & `ChatHub` | `/api/Chat`, `/chatHub` | Chat partners, message history, and real-time SignalR messaging |
| `ImageUploadController` / `UploadController` | `/api/ImageUpload`, `/api/Upload` | Upload item images and chat attachments |

---

## Configuration & Security Notes

- **Secrets Management**: Never commit production `Jwt:SecretKey`, `Encryption:Key`, `EmailSettings:SmtpPass`, or Google Maps API keys to public repositories. Move sensitive values to environment variables or `dotnet user-secrets` before deploying.
- **Model Weights**: Large pretrained weights (such as BLIP, GroundingDINO, and SAM checkpoints) should be excluded from Git via `.gitignore` and downloaded separately or tracked with Git LFS.
