# Bunny

A private, fully-encrypted cloud storage and file-sharing service with a dedicated desktop client for secure file management.

> [!WARNING]
> **Bunny is being superseded by [WebBunny](https://webbunny.app).** </br>
> This repository is no longer actively maintained

## Overview

Bunny is a self-hosted encrypted cloud storage solution built with ASP.NET Core, featuring end-to-end encryption for complete file anonymity. Files are encrypted down to their names, ensuring maximum privacy. The system includes both a web server component and a WPF desktop client for seamless file access and management.

## Key Features

### Complete Encryption
- **AES Encryption** - All files, configurations, and metadata fully encrypted
- **Encrypted Filenames** - Even file names are encrypted on the server
- **Unique Keys** - Encryption keys generated at first launch, unique per server instance. Media uploaded since late 2026 use a per-server media key with a random IV per file; older media keep the original key and stay readable
- **Memory-Only Decryption** - Files decrypted via streaming, never stored decrypted on server
- **Memory efficiency** - Large files (e.g., 5GB) stream-decrypted without consuming equivalent memory

### Desktop Client (WPF)
- Clean, cute-themed interface with detailed information display
- Real-time upload/download metrics (speed, percentage, progress)
- Simultaneous multi-file uploads and downloads
- Downloaded file tracking with purple highlighting and sorting
- File search feature
- Right-click context menu to open local file location
- Requires active user account and license

### File Management
Each file includes comprehensive metadata:
- Uploader information
- Upload date and time
- File size
- Original filename
- Publication status

User capabilities (account required):
- Upload files with progress tracking
- Download files with real-time metrics
- Rename files
- Delete files
- Publish files with optional password protection

- Resumable downloads and video seeking through HTTP Range requests
- File names of any language (including emoji), up to 255 characters

### Public File Sharing
- Generate public download links for individual files
- Optional password protection for published files
- Embedded preview for images and videos (MIME-type dependent)
- Share files with non-registered users securely

### Administration & Security

![Administrator Dashboard](admin-dashboard.png)
![Administrator License Management](license-management.png)
![Administrator Logs Management](logs-management.png)

**Initial Setup:**
- Administrator account key generated on first server launch
- Key written to application directory file
- Required for initial admin account creation

**Administrator Capabilities:**
- Access comprehensive system logs with IP protocols and error reports
- View detailed user action logs (file operations, uploads, downloads)
- Create, revoke, and manage user licenses
- Set license expiration dates
- Block, unblock and delete accounts (deleting frees the email and licenses)
- Check stored files for interrupted uploads, unpublish and delete files

**License System:**
- Licenses tied to specific user accounts
- HWID (Hardware ID) binding for enhanced security
- Hardware change detection requires admin license reassignment
- License ID includes HWID hash for verification
- Prevents unauthorized account sharing

### Account System
- Email and password authentication
- No public registration (admin-only user creation)
- License-based access control
- HWID verification on login

## Technical Architecture

### Server
- **Framework:** ASP.NET Core
- **Deployment:** Docker (Linux)
- **API:** RESTful endpoints for client-server communication
- **Encryption:** AES with server-unique keys
- **Streaming:** CryptoStream for efficient memory usage

### Client
- **Framework:** WPF (Windows Presentation Foundation)
- **Installation:** InnoSetup Script installer
- **Communication:** REST API integration
- **Platform:** Windows Desktop

### Data Storage
- Server data lives in `/app/content` (mount it), logs in `/app/log` (mount it to keep them)
- Encrypted JSON configurations
- Encrypted file storage
- Streaming decryption (no decrypted files on disk)
- Metadata stored with encryption

## Security Features

- End-to-end AES encryption
- Hardware-based license binding (HWID)
- Password-protected file sharing
- Comprehensive audit logging
- IP protocol tracking
- Encrypted configuration files
- Memory-only decryption processes
- Unique per-server encryption keys

## Setup & Installation

1. Deploy server using Docker on Linux
2. On first launch, encryption keys are automatically generated
3. Administrator key is written to application directory
4. Use admin key to create administrator account
5. Install desktop client using InnoSetup installer
6. Admin creates user licenses
7. Users log in with credentials on licensed hardware

## Use Cases

- Private file storage for individuals or small teams
- Secure file sharing with password protection
- Media hosting with embedded preview
- Controlled access file distribution
- Audit-compliant file management with detailed logging

---

*A personal project focused on privacy, security, and ease of use for encrypted cloud storage.*
