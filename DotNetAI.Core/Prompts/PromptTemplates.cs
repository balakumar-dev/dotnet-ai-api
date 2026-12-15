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
}
