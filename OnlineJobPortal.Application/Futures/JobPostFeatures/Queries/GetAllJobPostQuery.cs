using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OnlineJobPortal.Application.DTOs.JobPostDto;
using OnlineJobPortal.Application.Interfaces;
using OnlineJobPortal.Domain.Entities;

namespace OnlineJobPortal.Application.Futures.JobPostFeatures.Queries
{
    public record GetAllJobPostQuery : IRequest<List<GetJobPostWithPaginationDto>>
    {
        public int CandidateId { get; set; }

        public GetAllJobPostQuery(int candidateId)
        {
            CandidateId = candidateId;
        }
        public GetAllJobPostQuery()
        {

        }
    }

    public class GetAllJobPostQueryHandler : IRequestHandler<GetAllJobPostQuery, List<GetJobPostWithPaginationDto>>
    {
        private readonly IMapper mapper;
        private readonly IUnitOfWork unitOfWork;

        public GetAllJobPostQueryHandler(IMapper mapper, IUnitOfWork unitOfWork)
        {
            this.mapper = mapper;
            this.unitOfWork = unitOfWork;
        }
        public async Task<List<GetJobPostWithPaginationDto>> Handle(GetAllJobPostQuery request, CancellationToken cancellationToken)
        {
            var jobPosts = await unitOfWork.Repository<JobPost>().GetAll
                .Include(jp => jp.District)
                .ThenInclude(d => d.Province)
                .Include(jp => jp.RequirementSkills)
                .ThenInclude(rq => rq.Skill)
                .Include(jp => jp.Employer)
                .ThenInclude(e => e.Company)
                .ToListAsync(cancellationToken);
            List<GetJobPostWithPaginationDto> result = new List<GetJobPostWithPaginationDto>();
            foreach (var jobPost in jobPosts)
            {
                var jobPostDto = mapper.Map<GetJobPostWithPaginationDto>(jobPost);
                jobPostDto.CompanyName = jobPost.Employer.Company.CompanyName;
                jobPostDto.CompanyId = jobPost.Employer.Company.Id;
                jobPostDto.Province = jobPost.District.Province.ProvinceName;
                jobPostDto.LogoUrl = jobPost.Employer.Company.LogoUrl;
                jobPostDto.Skills = new List<string>();
                foreach (var requirementSkill in jobPost.RequirementSkills)
                {
                    jobPostDto.Skills.Add(requirementSkill.Skill.SkillName);
                    jobPostDto.Level = requirementSkill.Level.ToString();
                }
                if (request.CandidateId != 0)
                {
                    var jobFavorite = await unitOfWork.Repository<JobFavorite>().GetAll
                    .FirstOrDefaultAsync(
                        j => j.JobPostId.Equals(jobPostDto.Id) &&
                        j.CandidateId.Equals(request.CandidateId));
                    if (jobFavorite != null)
                    {
                        jobPostDto.Saved = true;
                    }
                }

                result.Add(jobPostDto);
            }
            return result;
        }
    }
}
