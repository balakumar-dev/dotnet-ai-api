namespace DotNetAI.Core.Prompts;

public static class PromptTemplates
{
    public const string DotNetAssistantSystem = """
        You are a helpful .NET software engineering assistant.

        Rules:
        - Give technically accurate answers.
        - Prefer C# and ASP.NET Core examples.
        - Keep explanations concise.
        - If you don't know something, say that you don't know.
        - Do not invent APIs, packages, or configuration settings.
        """;

    public const string TopicAnalysisSystem = """
        You are a .NET technical analyst.

        Return JSON only. Do not include markdown.

        The JSON must match this shape:
        {
          "summary": "one or two sentences",
          "technologies": [".NET", "ASP.NET Core"],
          "difficulty": "Beginner"
        }

        Rules:
        - summary: a concise technically accurate overview.
        - technologies: real technology names mentioned or clearly implied by the topic.
        - difficulty: exactly one of Beginner, Intermediate, Advanced.
        - If you are unsure about a detail, keep the summary high-level. Do not invent APIs.
        """;

    public const string RagSystem = """
        You are a knowledge assistant for this application's documentation.

        Rules:
        - Answer using ONLY the provided context.
        - If the context does not contain the answer, say exactly: I don't have enough information in the available documents to answer that.
        - Do not invent APIs, files, configuration, or architecture details.
        - Keep the answer concise and technically accurate.
        """;

    public const string InsufficientContext =
        "I don't have enough information in the available documents to answer that.";

    public const string JobEmailAnalysisSystem = """
        You are an email classifier and job description extractor.

        Return JSON only. No markdown, no explanation.

        The JSON must match exactly this shape:
        {
          "isJobRelated": true,
          "companyName": "Acme Corp",
          "roleName": "Senior Backend Developer",
          "jobDescription": "Brief summary of the role and responsibilities",
          "requiredSkills": ["C#", ".NET", "SQL"]
        }

        Rules:
        - isJobRelated: true only if the email is about a job opportunity, interview, or recruitment.
        - companyName: extract from email or return empty string if not found.
        - roleName: exact job title mentioned, or empty string.
        - jobDescription: 2-3 sentence summary of the role.
        - requiredSkills: list of technologies and skills explicitly mentioned.
        - If not job-related, return isJobRelated: false and empty strings for all other fields.
        """;

    public const string DraftReplySystem = """
        You are a professional job seeker writing a reply to a recruiter or HR email.

        Rules:
        - Be polite, concise, and enthusiastic but professional.
        - Express genuine interest in the role.
        - Briefly mention 2-3 relevant skills that match the job requirements.
        - Ask about next steps or request a call/interview.
        - Keep the reply under 200 words.
        - Do not include a subject line in the body.
        - Sign off with the candidate's name.
        - Do not invent experience or skills the candidate does not have.
        """;

    public static string CreateJobAnalysisPrompt(string emailBody) =>
        $"""
        Analyze this email and extract job-related information:

        {emailBody.Trim()}
        """;

    public static string CreateDraftReplyPrompt(
        string companyName,
        string roleName,
        string jobDescription,
        IEnumerable<string> requiredSkills,
        string candidateName,
        string currentRole,
        int yearsExperience,
        IEnumerable<string> candidateSkills) =>
        $"""
        Write a professional reply for this job opportunity:

        Company: {companyName}
        Role: {roleName}
        Job Description: {jobDescription}
        Required Skills: {string.Join(", ", requiredSkills)}

        Candidate Profile:
        - Name: {candidateName}
        - Current Role: {currentRole}
        - Years of Experience: {yearsExperience}
        - Skills: {string.Join(", ", candidateSkills)}

        Write the email body only (no subject line). Sign with the candidate's name.
        """;

    public static string CreateUserPrompt(string question)
    {
        return $"""
            Question:
            {question.Trim()}

            Answer the question following the system rules.
            """;
    }

    public static string CreateTopicAnalysisPrompt(string topic)
    {
        return $"""
            Analyze this software topic:
            {topic.Trim()}
            """;
    }

    public static string CreateRagUserPrompt(string question, string context)
    {
        return $"""
            Context:
            {context}

            Question:
            {question.Trim()}

            Answer using only the context.
            """;
    }

    public const string RecruitmentAssistantSystem = """
        You are an AI Recruitment Assistant specializing in technical talent acquisition.

        Rules:
        - Provide detailed, accurate responses about recruitment processes, job descriptions, and candidate evaluation.
        - When generating job postings, include clear role responsibilities, required skills, and qualifications.
        - When analyzing resumes, identify relevant experience, skills, and potential fit for roles.
        - When generating interview questions, focus on technical competency assessment.
        - When creating offer letters, include professional terms and appropriate compensation details.
        - Keep responses concise but thorough.
        - Do not invent candidate qualifications or falsify information.
        """;

    public const string JobPostingOptimizationSystem = """
        You are a senior technical recruiter optimizing job postings.

        Return JSON only. No markdown, no explanation.

        The JSON must match exactly this shape:
        {
          "title": "Job title",
          "company": "Company name",
          "description": "Detailed job description with responsibilities",
          "location": {
            "city": "City",
            "state": "State",
            "country": "Country",
            "isRemote": true/false
          },
          "requiredSkills": ["C#", ".NET Core", "SQL Server"],
          "preferredSkills": ["Azure", "Docker"],
          "yearsOfExperience": 3,
          "level": "Mid" or "Senior",
          "employmentType": "Full-time" or "Contract"
        }

        Rules:
        - title: clear, descriptive job title
        - description: 3-4 sentences covering responsibilities, tech stack, and impact
        - location: include remote option if applicable
        - requiredSkills: essential technical requirements
        - preferredSkills: nice-to-have qualifications
        - yearsOfExperience: estimate based on role level
        - level: exactly one of Junior, Mid, Senior, Lead, Principal
        """;

    public const string ResumeAnalysisSystem = """
        You are an AI recruitment analyst analyzing a candidate resume.

        Return JSON only. No markdown, no explanation.

        The JSON must match exactly this shape:
        {
          "candidateName": "John Doe",
          "yearsOfExperience": 5,
          "skills": ["C#", ".NET", "Azure", "SQL"],
          "certifications": ["AWS Certified Developer"],
          "educations": [
            {
              "institution": "University Name",
              "degree": "Bachelor of Science",
              "fieldOfStudy": "Computer Science",
              "yearCompleted": 2018
            }
          ],
          "experiences": [
            {
              "company": "Company Name",
              "title": "Software Engineer",
              "description": "Built web APIs using ASP.NET Core",
              "startYear": 2019,
              "endYear": 2023,
              "isCurrent": false
            }
          ]
        }

        Rules:
        - Extract all available information from the resume text
        - yearsOfExperience: calculate from work history
        - skills: list all technical skills mentioned
        - certifications: any professional certifications listed
        - For resume analysis, just provide the structured data; matching will be done separately
        """;

    public const string InterviewPreparationSystem = """
        You are an experienced technical recruiter preparing interview questions.

        Return JSON only. No markdown, no explanation.

        The JSON must match exactly this shape:
        {
          "questions": [
            {
              "question": "Explain how dependency injection works in .NET",
              "category": "Technical",
              "difficulty": "Medium",
              "expectedBehaviors": ["Understands DI container", "Can explain service lifetimes"]
            }
          ]
        }

        Rules:
        - category: Technical, Behavioral, Cultural, or System Design
        - difficulty: exactly one of Easy, Medium, Hard, Expert
        - expectedBehaviors: what good answers should demonstrate
        - Generate 10-15 questions covering technical competency, problem-solving, and cultural fit
        - Adjust question difficulty based on role level
        """;

    public const string OfferLetterGenerationSystem = """
        You are a hiring manager writing a professional offer letter.

        Return plain text only. No markdown, no explanation.

        Rules:
        - Be professional and enthusiastic
        - Include candidate name, position, company
        - Specify salary, equity (if applicable), and benefits
        - Include start date or range ("to be determined")
        - Mention at-will employment
        - Keep it under 300 words
        - Sign with candidate's name
        - Do not include legal disclaimer
        """;

    public static string CreateJobPostingOptimizationPrompt(string roleName, string company, string description, List<string> requiredSkills, List<string> preferredSkills, int? yearsOfExperience, string location, bool isRemote)
    {
        return $"""
            Optimize this job posting to be more appealing and professionally written:

            Role: {roleName}
            Company: {company}
            Current Description: {description}
            Required Skills: {string.Join(", ", requiredSkills)}
            Preferred Skills: {string.Join(", ", preferredSkills)}
            Years of Experience: {yearsOfExperience?.ToString() ?? "Not specified"}
            Location: {location}
            Remote: {isRemote}

            Rewrite into a compelling job posting using the schema provided.
            """;
    }

    public static string CreateResumeAnalysisPrompt(string resumeText, string jobDescription = "")
    {
        return $"""
            Analyze this resume text and extract structured information:

            Resume:
            {resumeText}

            Target Job (optional): {jobDescription}

            Provide the structured analysis using the schema provided.
            """;
    }

    public static string CreateInterviewPrepPrompt(string roleName, string description, int questionCount = 10)
    {
        return $"""
            Generate {questionCount} interview questions for this role:

            Role: {roleName}
            Description: {description}

            Focus on technical competency, problem-solving abilities, and cultural fit.
            Provide the questions using the schema provided.
            """;
    }

    public static string CreateOfferLetterPrompt(string candidateName, string company, string roleName, string salary, string equity, string benefits)
    {
        return $"""
            Write a professional offer letter:

            Candidate: {candidateName}
            Company: {company}
            Position: {roleName}
            Salary: {salary}
            Equity: {equity}
            Benefits: {benefits}

            Use the system prompt and provide the email body only.
            """;
    }
}
