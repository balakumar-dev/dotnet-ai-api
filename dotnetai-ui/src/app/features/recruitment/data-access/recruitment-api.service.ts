import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiUrlService } from '../../../core/http/api-url.service';
import {
  InterviewPrep,
  JobPosting,
  MatchResult,
  OfferLetter,
  ResumeAnalysis,
} from '../models/recruitment.models';

export interface JobPostingRequest {
  roleName: string;
  company: string;
  description: string;
  requiredSkills: string[];
  preferredSkills: string[];
  yearsOfExperience: number | null;
  level: string;
  location: string;
  isRemote: boolean;
}

export interface ResumeAnalysisRequest {
  resumeText: string;
  jobDescription?: string;
}

export interface CandidateMatchingRequest {
  jobDescription: string;
  candidateResumes: string[];
  topK?: number;
}

export interface InterviewPrepRequest {
  job: JobPosting;
  questionCount?: number;
}

export interface OfferLetterRequest {
  candidateName: string;
  job: JobPosting;
  compensation: {
    salary: string;
    equity: string;
    benefits: string;
    startDate: string;
  };
}

@Injectable({ providedIn: 'root' })
export class RecruitmentApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(ApiUrlService) as ApiUrlService;

  optimizeJobPosting(request: JobPostingRequest): Observable<JobPosting> {
    return this.http.post<JobPosting>(
      this.apiUrl.resolve('recruitment/job-posting'),
      request,
    );
  }

  analyzeResume(request: ResumeAnalysisRequest): Observable<ResumeAnalysis> {
    return this.http.post<ResumeAnalysis>(
      this.apiUrl.resolve('recruitment/analyze-resume'),
      request,
    );
  }

  matchCandidates(request: CandidateMatchingRequest): Observable<MatchResult> {
    return this.http.post<MatchResult>(
      this.apiUrl.resolve('recruitment/match-candidates'),
      request,
    );
  }

  generateInterviewQuestions(request: InterviewPrepRequest): Observable<InterviewPrep> {
    return this.http.post<InterviewPrep>(
      this.apiUrl.resolve('recruitment/interview-prep'),
      request,
    );
  }

  generateOfferLetter(request: OfferLetterRequest): Observable<OfferLetter> {
    return this.http.post<OfferLetter>(
      this.apiUrl.resolve('recruitment/offer-letter'),
      request,
    );
  }
}