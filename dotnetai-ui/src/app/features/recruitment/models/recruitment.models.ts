export interface JobPosting {
  title: string;
  company: string;
  description: string;
  requiredSkills: string[];
  preferredSkills: string[];
  yearsOfExperience: number | null;
  level: string;
  location: Location;
  compensation: Compensation;
  employmentType: string;
  postedAt: string | null;
}

export interface Location {
  city: string;
  state: string;
  country: string;
  isRemote: boolean;
}

export interface Compensation {
  minSalary: number | null;
  maxSalary: number | null;
  currency: string;
  includesBenefits: boolean;
  equity: string;
}

export interface ResumeAnalysis {
  candidateName: string;
  yearsOfExperience: number | null;
  skills: string[];
  certifications: string[];
  educations: Education[];
  experiences: Experience[];
  strengths: string[];
  areasForImprovement: string[];
}

export interface Education {
  institution: string;
  degree: string;
  fieldOfStudy: string;
  yearCompleted: number | null;
}

export interface Experience {
  company: string;
  title: string;
  description: string;
  startYear: number | null;
  endYear: number | null;
  isCurrent: boolean;
}

export interface MatchResult {
  job: JobPosting;
  matchedCandidates: Candidate[];
  recommendedCandidates: Candidate[];
}

export interface Candidate {
  id: string;
  name: string;
  resume: ResumeAnalysis;
  compatibilityScore: number;
}

export interface InterviewPrep {
  job: JobPosting;
  questions: InterviewQuestion[];
  generatedAt: string;
}

export interface InterviewQuestion {
  question: string;
  category: string;
  difficulty: string;
  expectedBehaviors: string[];
}

export interface OfferLetter {
  candidateName: string;
  company: string;
  job: JobPosting;
  body: string;
  generatedAt: string;
}