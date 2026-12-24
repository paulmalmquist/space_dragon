# The family's website

A small website to open on any phone, tablet or computer. The front page plays **Little Lights**. A second page shows each new 3D model beside today's: drag across the picture to compare them.

Railway hosts it, free, from the `family-site` branch. Nothing runs on a server, and nothing on it calls another website. Anyone with the link can open it, and search engines are asked to skip it.

## How it stays current

The [asset workshop](../asset-workshop/README.md) rebuilds the site after every run and adds a commit to `family-site`. Railway publishes that commit by itself.

**New models appear on their own. Games don't.** [toys.json](toys.json) names one exact, checked file for each toy, and the build stops if the file is any different. To publish a newer version, play it first, then change its `commit` and `sha256`.

## Try it on this computer

```sh
python3 tools/family-site/build.py <workshop's look folder> <workshop's make folder> artifacts/family-site
python3 -m http.server --directory artifacts/family-site 8080
```

## What belongs here

- Things the family can play, and pictures of ordinary objects.
- Never: photos, voices, a family likeness, play notes about the kids, keys or passwords.
- Paul decides what else goes on it. The older browser games aren't here yet. The town drive uses the real house and street, so that one is his call.
